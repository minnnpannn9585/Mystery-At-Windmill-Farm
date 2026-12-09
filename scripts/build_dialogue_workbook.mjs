import fs from "node:fs/promises";
import path from "node:path";
import {tmpdir} from "node:os";
import {pathToFileURL} from "node:url";
import {createRequire} from "node:module";

const require = createRequire(import.meta.url);
const {Workbook, SpreadsheetFile} = await import(pathToFileURL(require.resolve("@oai/artifact-tool")).href);
const JSZip = require("jszip");

const [input, output] = process.argv.slice(2);
if (!input || !output) throw new Error("Usage: build_dialogue_workbook.mjs rows.json output.xlsx");

const records = JSON.parse(await fs.readFile(input, "utf8"));
const wb = Workbook.create();
const chapterRows = new Map();
for (const row of records) {
  if (!chapterRows.has(row.sheet)) chapterRows.set(row.sheet, []);
  chapterRows.get(row.sheet).push(row);
}
const titles = ["剧情段落", "类型", "说话人", "中文", "英文", "出现条件", "定位编号", "上次中文", "上次英文"];
const paper = "#FFF6DE", dark = "#233B50", rule = "#9DB3BD";
const font = "Helvetica Neue";
function setup(sheet, title, lastCol, bottom) {
  sheet.showGridLines = false;
  const page = sheet.getRange("B2:" + lastCol + bottom);
  page.format.font = {name:font, size:10, color:dark};
  page.format.verticalAlignment = "center";
  sheet.getRange("A1").format.columnWidth = 2.83203125;
  sheet.getRange("B2").values = [[title]];
  sheet.getRange("B2").format.font = {name:font, size:14, bold:true, color:dark};
  sheet.getRange("B2:" + lastCol + "2").format.borders = {bottom:{style:"thin", color:rule}};
  sheet.getRange("B2").format.rowHeight = 24;
  sheet.getRange("B3").values = [[sheet.name]];
  sheet.getRange("B3").format.font.color = "#526D76";
  sheet.getRange("B4").format.rowHeight = 7;
}
const readme = wb.worksheets.add("START.HERE");
setup(readme,"角色对白编辑指南","C",18);
readme.tabColor = "#526F62";
readme.getRange("B1").format.columnWidth = 24;
readme.getRange("C1").format.columnWidth = 95;
const guide = [
  ["查找对白","选择剧情工作表。在第 6 行筛选剧情段落、类型或说话人，即可找到对应台词。"],
  ["修改文字","每行一条对白。编辑 E 列的中文或 F 列的英文，保留同一行的说话人及出现条件。"],
  ["共享译文","相同的中文共用一条英文译文。若某个场景需要单独措辞，可一起修改该行的中文和英文。"],
  ["排序","使用表头的筛选按钮排序，定位编号和上次导入的文字会跟随整行移动。"],
  ["导入游戏","保存并关闭工作簿，双击同一文件夹里的「导入对白.command」。导入成功后，可重新打开这份表继续编辑。"],
  ["从终端导入","在项目根目录执行下列命令。先检查，再导入。"],
  ["检查改动","python3 scripts/dialogue_workbook.py check"],
  ["写入改动","python3 scripts/dialogue_workbook.py apply"],
];
readme.getRange("B5:C12").values = guide;
readme.getRange("B5:B12").format.font.bold = true;
readme.getRange("B5:B12").format.fill = "#E7EEF0";
readme.getRange("B5:C12").format.wrapText = true;
readme.getRange("B5:C12").format.rowHeight = 34;
readme.getRange("C11:C12").format.fill = "#F3F5F6";
// Estimate wrapped lines using full widths for Chinese glyphs and half widths for Latin.
function wrappedLines(text, columnWidth) {
  let lines = 0;
  for (const paragraph of text.split("\n")) {
    let width = 0;
    for (const glyph of paragraph) width += glyph.codePointAt(0) > 255 ? 2 : 1;
    lines += Math.max(1, Math.ceil(width / (columnWidth * 0.90)));
  }
  return lines;
}

const chapters = [];
for (const [name, rows] of chapterRows) {
  const sh = wb.worksheets.add(name);
  const last = rows.length + 6;
  chapters.push(sh);
  setup(sh, "风车农场角色对白", "G", last);
  const widths = [21, 13, 14, 44, 56, 33, 36, 60, 77];
  widths.forEach((width, i) => { sh.getCell(0, i + 1).format.columnWidth = width; });
  sh.getRange("B5").values = [["在 E、F 列编辑中英文对白"]];
  sh.getRange("B5").format.font.italic = true;
  sh.getRange("B6:J6").values = [titles];

  const data = rows.map(row => [
    row.scene, row.kind, row.speaker, row.zh, row.en, row.condition, row.id, row.zh, row.en
  ].map(value => value ?? ""));
  const dataRange = sh.getRange("B7:J" + last);
  dataRange.format.font = {name: font, size: 10, color: dark};
  dataRange.setNumberFormat("@");
  dataRange.values = data;
  sh.getRange("B7:G" + last).format.wrapText = true;
  sh.getRange("E7:F" + last).format.fill = paper;
  sh.getRange("D7:D" + last).format.font.bold = true;

  const table = sh.tables.add("B6:J" + last, true, "Dialogue" + chapters.length);
  table.style = "TableStyleLight1";
  table.showBandedRows = false;
  table.showFilterButton = true;
  const headers = sh.getRange("B6:J6");
  headers.format.fill = dark;
  headers.format.font = {name: font, size: 10, bold: true, color: "#FFFFFF"};
  headers.format.horizontalAlignment = "center";
  headers.format.rowHeight = 22;
  for (let i = 0; i < rows.length; i++) {
    const height = Math.max(...data[i].slice(0, 6).map((text, col) => wrappedLines(text, widths[col])));
    const row = sh.getRange(`B${i + 7}:G${i + 7}`);
    row.format.rowHeight = height === 1 ? 16 : height * 16 + 3;
    if (i === 0 || rows[i-1].scene !== rows[i].scene) {
      row.format.borders = {top: {style: "thin", color: rule}};
    }
  }
  sh.freezePanes.freezeRows(6);
  sh.freezePanes.freezeColumns(4);
}
wb.recalculate();
const errorScan = await wb.inspect({kind:"match",searchTerm:"#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!",options:{useRegex:true,maxResults:5}});
console.log("Formula scan:",errorScan.ndjson.slice(0,350));
// Render the same ranges used for the editorial review, when requested.
if (process.env.DIALOGUE_PREVIEW_DIR) {
  const dir = process.env.DIALOGUE_PREVIEW_DIR;
  await fs.mkdir(dir, {recursive:true});
  for (const [index, sheet] of [readme, ...chapters].entries()) {
    const span = index === 0 ? "A1:C12" : "A1:G" + Math.min(10, chapterRows.get(sheet.name).length + 6);
    const preview = await wb.render({sheetName:sheet.name, range:span, scale:.9, format:"png"});
    await fs.writeFile(path.join(dir,String(index).padStart(2,"0")+".png"),
                       new Uint8Array(await preview.arrayBuffer()));
  }
}
const work = await fs.mkdtemp(path.join(tmpdir(),"dialogue-xlsx-"));
try {
  const tempBook = path.join(work,"export.xlsx");
  await (await SpreadsheetFile.exportXlsx(wb)).save(tempBook);
  const zip = await JSZip.loadAsync(await fs.readFile(tempBook));
  // The table covers B:J so that the locator and the baseline texts follow every sort.
  // Artifact Tool exports column widths but doesn't expose column visibility.
  for (let i=0; i<chapters.length; i++) {
    const name = "xl/worksheets/sheet" + (i+2) + ".xml";
    let xml = await zip.file(name).async("string");
    let hidden = 0;
    xml = xml.replace(/<(?:\w+:)?col\s[^>]+>/g, col => {
      if (!/\bmin="(?:8|9|10)"/.test(col)) return col;
      hidden++;
      return col.replace(/hidden="0"/, 'hidden="1"');
    });
    if (hidden!==3 || !/topLeftCell="E7"/.test(xml)) throw new Error("Missing dialogue table columns or frozen headers in "+name);
    zip.file(name,xml);
  }
  await fs.mkdir(path.dirname(output), {recursive:true});
  await fs.writeFile(output,await zip.generateAsync({type:"nodebuffer",compression:"DEFLATE"}));
} finally {
  await fs.rm(work,{recursive:true,force:true});
}
