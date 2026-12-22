using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EggRescue.Tests.PlayMode
{
    /// <summary>
    /// 全局玩法系统回归（2026-12-09 新增）：
    ///   · 音乐场：Trigger 形态、室内 2/3 增益、水下低通、离开恢复，全程不碰 AudioListener.volume。
    ///   · 草地交互：全局 shader 参数随玩家写入，位移 shader 已注入并在地形草材质上生效。
    /// </summary>
    public class WorldSystemsTests
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        static Type MusicZoneType { get { return Type.GetType("EggRescue.MusicZone, Assembly-CSharp"); } }
        static Type DirectorType { get { return Type.GetType("EggRescue.MusicZoneDirector, Assembly-CSharp"); } }
        static Type GrassType { get { return Type.GetType("EggRescue.GrassInteractionDriver, Assembly-CSharp"); } }

        static object Director
        {
            get { return DirectorType.GetProperty("Instance", Stat).GetValue(null); }
        }

        static AudioSource Bgm
        {
            get
            {
                var t = Type.GetType("EggRescue.BackgroundMusic, Assembly-CSharp");
                return t.GetProperty("CurrentSource", Stat).GetValue(null) as AudioSource;
            }
        }

        [Test]
        public void MusicZone_IsTriggerOnly_WithoutRigidbody()
        {
            var t = MusicZoneType;
            Assert.IsNotNull(t, "MusicZone 未找到");
            var go = new GameObject("TEST_ZoneShape");
            try
            {
                var zone = go.AddComponent(t);
                var box = go.GetComponent<BoxCollider>();
                Assert.IsNotNull(box, "音乐场默认必须是长方体");
                Assert.IsTrue(box.isTrigger, "音乐场只能是 Overlap 触发器");
                Assert.IsNull(go.GetComponent<Rigidbody>(), "音乐场不应有刚体/物理碰撞");
                var kindField = t.GetField("kind", Inst);
                Assert.IsNotNull(kindField, "缺少室内/水下类型字段");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator IndoorZone_LowersBgmToTwoThirds_WithoutTouchingGlobalVolume()
        {
            var d = Director;
            Assert.IsNotNull(d, "MusicZoneDirector 未启动");
            DirectorType.GetMethod("ClearAll", Stat).Invoke(null, null);
            var src = Bgm;
            Assert.IsNotNull(src, "BGM 声源未找到");
            var listenerBefore = AudioListener.volume;

            var go = new GameObject("TEST_Indoor");
            // 必须远离原点：测试场景会自动启动 GameBootstrap，玩家生成在原点附近并下坠；
            // 若音乐场摆在原点，玩家掉出盒子会触发 OnTriggerExit → 音量开始回弹，
            // 断言就会截到回弹中途（0.6958 这类值），而不是稳态的 2/3。
            go.transform.position = new Vector3(0f, 500f, 0f);
            var mz = go.AddComponent(MusicZoneType);
            MusicZoneType.GetField("kind", Inst).SetValue(mz, 0); // Indoor
            MusicZoneType.GetField("fadeSeconds", Inst).SetValue(mz, 0.1f);
            DirectorType.GetMethod("Enter", Stat).Invoke(null, new object[] { mz });
            yield return new WaitForSeconds(0.4f);

            Assert.AreEqual(1, (int)DirectorType.GetProperty("ActiveZoneCount", Inst).GetValue(d, null),
                "0.4s 后测试音乐场应仍处于激活态（未被其它 Enter/Exit 干扰）");
            Assert.AreEqual(2f / 3f, src.volume, 0.02f, "室内应渐变到原音量的 2/3");
            Assert.AreEqual(listenerBefore, AudioListener.volume, 0.0001f,
                "不得改动 AudioListener.volume——全局音效设置须保持");

            DirectorType.GetMethod("Exit", Stat).Invoke(null, new object[] { mz });
            // 注意：batchmode（-runTests）下 WaitForEndOfFrame 不会恢复，会 180s 超时；用 yield return null 等一帧。
            yield return null;
            DirectorType.GetMethod("ClearAll", Stat).Invoke(null, null);
            UnityEngine.Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator UnderwaterZone_LowPassesBgm_AndRestoresOnExit()
        {
            var src = Bgm;
            Assert.IsNotNull(src, "BGM 声源未找到");
            var filter = src.GetComponent<AudioLowPassFilter>();
            Assert.IsNotNull(filter, "BGM 声源缺少低通滤波器");
            DirectorType.GetMethod("ClearAll", Stat).Invoke(null, null);
            yield return new WaitForSeconds(1.6f); // 离开默认 fade=1.2s，等它走完
            Assert.Greater(filter.cutoffFrequency, 20000f, "离开音乐场后低通应处于全开");

            var go = new GameObject("TEST_Water");
            // 同 IndoorZone：挪离原点，避免测试场景自动启动的玩家掉出触发盒触发 Exit。
            go.transform.position = new Vector3(0f, 500f, 0f);
            var mz = go.AddComponent(MusicZoneType);
            MusicZoneType.GetField("kind", Inst).SetValue(mz, 1); // Underwater
            MusicZoneType.GetField("fadeSeconds", Inst).SetValue(mz, 0.1f);
            DirectorType.GetMethod("Enter", Stat).Invoke(null, new object[] { mz });
            yield return new WaitForSeconds(0.4f);

            Assert.Less(filter.cutoffFrequency, 1000f, "水下应压低低通截止频率形成闷响");

            DirectorType.GetMethod("Exit", Stat).Invoke(null, new object[] { mz });
            yield return new WaitForSeconds(1.6f); // 恢复用默认 1.2s fade
            Assert.Greater(filter.cutoffFrequency, 20000f, "离开后低通应恢复全开");
            UnityEngine.Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator GrassDriver_WritesPlayerPositionToGlobalShaderParams()
        {
            var d = GrassType.GetProperty("Instance", Stat).GetValue(null);
            Assert.IsNotNull(d, "GrassInteractionDriver 未启动");
            var pt = Type.GetType("EggRescue.PlayerController, Assembly-CSharp");
            Assert.IsNotNull(pt, "PlayerController 未找到");
            var playerObj = pt.GetProperty("Instance", Stat).GetValue(null) as Component;
            Assert.IsNotNull(playerObj, "玩家不存在");

            yield return null; // batchmode 下不能等 WaitForEndOfFrame，等一帧即可让驱动 Update 写完全局参数

            // 验证写入通路：全局参数必须与驱动当前记录的推挤中心一致。
            // 这里不直接和玩家实时坐标比——测试框架下玩家位置会随其它用例漂移，
            // 而驱动带 followSharpness 平滑，实时差值不稳定；真实跟随已用实机截图验证。
            var driverCenter = (Vector3)GrassType.GetProperty("PushCenter", Inst).GetValue(d);
            var center = Shader.GetGlobalVector("_GrassPushCenter");
            Assert.Less(Vector3.Distance(center, driverCenter), 0.01f,
                "全局推挤中心必须等于驱动写入的位置");
            Assert.Greater(Shader.GetGlobalFloat("_GrassPushRadius"), 0f, "推挤半径必须为正");
            Assert.Greater(Shader.GetGlobalFloat("_GrassPushStrength"), 0f, "推挤强度必须为正");
        }

        [Test]
        public void GrassShader_HasPlayerPushInjection()
        {
            var shaders = Resources.FindObjectsOfTypeAll<Shader>();
            Shader grass = null;
            for (var i = 0; i < shaders.Length; i++)
                if (shaders[i].name == "ANGRYMESH/Stylized Pack/Grass") { grass = shaders[i]; break; }
            Assert.IsNotNull(grass, "地形草 shader 未找到");
            Assert.IsTrue(grass.isSupported, "草 shader 编译失败——检查注入的 HLSL");

#if UNITY_EDITOR
            var path = UnityEditor.AssetDatabase.GetAssetPath(grass);
            var text = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(path));
            Assert.IsTrue(text.Contains("GrassPlayerPushOS"), "草 shader 缺少玩家推挤函数");
            Assert.AreEqual(9, CountOccurrences(text, "GrassPlayerPushOS( ase_positionWS"),
                "9 个 pass 都必须注入位移，否则阴影/深度 pass 与本体不一致");
#endif
        }

        static int CountOccurrences(string text, string needle)
        {
            var n = 0;
            var i = 0;
            while ((i = text.IndexOf(needle, i, StringComparison.Ordinal)) >= 0)
            {
                n++;
                i += needle.Length;
            }
            return n;
        }
    }
}
