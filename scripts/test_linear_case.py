#!/usr/bin/env python3
"""Offline regression checks for the playable Chinese B script. Run from any cwd.

These model the data gates without driving a Unity scene. Exercise scene input,
puzzles, character positioning, camera and save I/O in the engine as well.
"""
import itertools
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ACTIONS = json.loads((ROOT / 'Assets/Resources/GameData/linear_case.json').read_text(encoding='utf-8'))['actions']
BY_ID = {a['id']: a for a in ACTIONS}
TRACES = ('chickCharcoal', 'chickDown', 'chickEaves')
RESIDENT = ('catDoor', 'catBowl', 'catFur', 'catMarks')

def open_(key, facts):
    a = BY_ID[key]
    count = lambda ids: sum(k in facts for k in a.get(ids, []))
    return (key not in facts and not count('until')
            and count('requires') == len(a.get('requires', []))
            and (not a.get('any') or count('any') >= max(1, a.get('count', 1)))
            and (not a.get('unlessAny') or count('unlessAny') < max(1, a.get('unlessCount', 1))))

def step(state, *actions):
    for key in actions:
        if not open_(key, state):
            raise AssertionError('Cannot take %s with %s' % (key, sorted(state)))
        state = state.union([key], BY_ID[key].get('grants', []))
    return state

def playable(facts):
    return {a['id'] for a in ACTIONS if open_(a['id'], facts)}

def stock(facts):
    return {a['id'] for a in ACTIONS if a.get('price', 0) and open_(a['id'], facts)}

def route_to_cat(traces=TRACES[:2], remedy='henRemedy', site=('windowTracks', 'eggBoard'), resident=RESIDENT[:2]):
    return ('commission', 'chicksMeet', *traces, 'chicksMonster', 'frogMeet', 'frogWords', 'dogWakeLook',
            'dogWitness', 'roofLook', 'wallInspect', 'dogCall', remedy, 'waterTaken', 'dogSober',
            'ladderBorrow', 'ladderSet', 'crowMeet', 'stoneSketch', 'chicksConfess', *site, 'daisyGuess',
            'greyFeather', 'cuihuaFeather', 'pigeonTalk', 'pitHoof', 'sheepStep', 'mudFeather', 'daisyAdmits',
            'bootsHeard', 'dogTrail', 'bridgeStep', 'dogDoor', 'doorTried', *resident, 'catReveal', 'catTasks')

FREE_FISH = ('greenSeen', 'frogStart', 'frogRound1', 'frogRound2', 'frogRound3', 'fishTaken', 'fishGiven')
CASE = ('bucketFound', 'bootsFound', 'bucketTold', 'bootsTold', 'caseTold')
FINISH = ('windowOpen', 'comicDone', 'caseClosed')
def before(key):
    route = route_to_cat() + CASE + FREE_FISH + FINISH
    return step(frozenset(), *route[:route.index(key)])

class CaseDataTests(unittest.TestCase):
    def test_english_dialogue_coverage(self):
        catalog = json.loads((ROOT / 'Assets/Resources/Localization/catalog.json').read_text(encoding='utf-8'))
        lines = {entry['zh']: entry['en'] for entry in catalog['lines']}
        names = {entry['zh']: entry['en'] for entry in catalog['names']}
        for action in ACTIONS:
            display_text = [text for text in (action['label'], action.get('question')) if text]
            display_text.extend(action.get('answers', []))
            for field in ('lines', 'after', 'wrong'):
                for raw in action.get(field, []):
                    speaker, body = re.sub(r'^(?:\[[^]]+\]\s*)+', '', raw).split('　', 1)
                    display_text.append(body.strip())
                    with self.subTest(action=action['id'], speaker=speaker):
                        self.assertTrue(names.get(speaker))
                        self.assertNotRegex(names[speaker], r'[\u3400-\u9fff]')
            for source in display_text:
                with self.subTest(action=action['id'], text=source):
                    self.assertTrue(lines.get(source))
                    self.assertNotRegex(lines[source], r'[\u3400-\u9fff]')

    def test_unique_names_resolved_dependencies_and_clean_dialogue(self):
        self.assertEqual(len(BY_ID), len(ACTIONS))
        fact_names = set(BY_ID).union(*(a.get('grants', ()) for a in ACTIONS))
        allowances = fact_names | {'feeOffered'}
        for a in ACTIONS:
            k = a['id']
            self.assertTrue(a['target'], k)
            for group in ['requires', 'any', 'until', 'unlessAny']:
                rules = a.get(group, [])
                self.assertTrue(set(rules) <= fact_names, (k, group))
                self.assertEqual(len(set(rules)), len(rules), (k, group))
            self.assertLessEqual(a.get('count', 0), len(a.get('any', [])), k)
            self.assertLessEqual(a.get('unlessCount', 0), len(a.get('unlessAny', [])), k)
            for prop in ('lines','after','wrong','notes'):
                for s in a.get(prop, []):
                    for guard in re.findall(r'\[!?([^]]+)\]', s):
                        self.assertIn(guard, allowances, (k, prop))
                    if prop != 'notes':
                        self.assertRegex(re.sub(r'^\[[^]]+\]', '', s), r'^\S+　\S+', (k, s))
            self.assertFalse(any(x in a.get('objective','') for x in ['Q0','Q1','L0','E0','E1','E2','E3']), k)
        self.assertEqual({a['puzzle'] for a in ACTIONS if a.get('puzzle')},
                         {'Q%02d'%i for i in range(1,20)} | {'L%02d'%i for i in range(1,6)})
        for i in range(1,4):
            a = BY_ID['frogRound%d'%i]
            self.assertEqual(3, len(set(a['answers'])))
            self.assertEqual(2, a['correct'])
            wrong_choices = [j for j in range(len(a['answers'])) if j != a['correct']]
            self.assertEqual(wrong_choices, list(range(len(a['wrong']))))
            for reply in a['wrong']:
                speaker, body = reply.split('　', 1)
                self.assertEqual(speaker, '悲伤蛙')
                self.assertTrue(body.strip())
                self.assertNotIn(reply, a.get('lines', []) + a.get('after', []))

    def test_extra_clues_stay_available_until_their_story_deadlines(self):
        for group, gate, limit in ((TRACES, 'chicksMonster', 'chicksConfess'),
                                   (RESIDENT, 'catReveal', 'windowOpen')):
            for taken in itertools.combinations(group, 2):
                options = set(group) - set(taken)
                ready = before(gate).difference(group).union(taken)
                state = step(ready, gate)
                self.assertTrue(options <= playable(state))
                state = before(limit).difference(group).union(taken)
                self.assertTrue(options <= playable(state))
                self.assertFalse(options & playable(step(state, limit)))
        self.assertFalse(open_('catMarks', before('doorTried')))
        self.assertFalse(open_('bootsFound', before('catTasks')))

    def test_opening_and_case_gates(self):
        self.assertEqual({'commission'}, {x for x in playable(set()) if not BY_ID[x].get('optional')})
        self.assertFalse(stock(set()))
        self.assertFalse(open_('chicksMonster', before('chicksMeet')))
        for trace in TRACES:
            s = step(before('chickCharcoal'), trace)
            self.assertFalse(open_(trace,s)); self.assertFalse(open_('chicksMonster',s))
        s=before('chicksConfess')
        self.assertFalse(any(open_(k,s) for k in ['dogTrail','greyFeather','windowTracks','cuihuaFeather','pitHoof']))
        for k in ['windowTracks','eggBoard','daisyGuess','greyFeather','cuihuaFeather','pigeonTalk','pitHoof',
                  'sheepStep','mudFeather','daisyAdmits','bootsHeard']:
            self.assertFalse(open_('dogTrail', before(k)),k)
        self.assertFalse(open_('mudFeather',before('sheepStep')))
        self.assertFalse(open_('catTasks',before('catReveal')))
        self.assertFalse(open_('comicDone',before('windowOpen')))
        self.assertFalse(open_('caseClosed',before('comicDone')))
        self.assertFalse(open_('snailEnd',before('caseClosed')))

    def test_all_first_area_and_resident_choices(self):
        n = 0
        for traces, remed, site, resident in itertools.product(itertools.permutations(TRACES,2),
            ['henRemedy','chickRemedy','mouseRemedy'], [('windowTracks','eggBoard'),('eggBoard','windowTracks')],
            itertools.permutations(RESIDENT,2)):
            primary = route_to_cat(traces,remed,site,resident)
            s = step(frozenset(), *primary, *CASE, *FREE_FISH, *FINISH)
            self.assertIn('caseClosed',s)
            self.assertFalse(any(open_(k,s) for k in TRACES + RESIDENT))
            if remed!='mouseRemedy': self.assertFalse(any(BY_ID[k].get('price',0) for k in primary))
            n+=1
        self.assertEqual(432,n)

    def test_frog_shop_and_partial_round_recovery(self):
        s = step(frozenset(), *route_to_cat())
        self.assertFalse(open_('frogStart',s)); self.assertFalse(open_('fishTaken',s))
        for index in range(1,4):
            before_round = step(s,'greenSeen','frogStart',*['frogRound%d'%j for j in range(1,index)])
            # A failed choice has no action to commit; reloading these facts must leave that exact round.
            restored=set(json.loads(json.dumps(sorted(before_round))))
            self.assertEqual(['frogRound%d'%index],[k for k in ['frogRound1','frogRound2','frogRound3'] if open_(k,restored)])
            after_buy=step(restored,'paidFrog','frogShortcut')
            self.assertTrue(open_('fishTaken',after_buy))
            self.assertFalse(open_('frogRound%d'%index,after_buy))
        for seq in [('paidFrog','frogShortcut'), ('paidFrog','frogStart','frogRound1','frogRound2','frogRound3')]:
            got=step(s,*seq,'fishTaken','fishGiven')
            self.assertNotIn('greenSeen',got); self.assertFalse(open_('paidFrog',got))
            self.assertFalse(open_('windowOpen',got)); self.assertTrue(open_('bucketFound',got))
            self.assertIn('caseClosed',step(got,*CASE,*FINISH))

    def test_every_red_house_interleaving(self):
        # Explore *states*, preserving every combination reachable by interleaving the two lines.
        start=step(frozenset(),*route_to_cat())
        steps=set(CASE+FREE_FISH+FINISH+('paidFrog','frogShortcut'))
        queue=[start]; visited={start}; wins=0
        while queue:
            s=queue.pop()
            self.assertEqual('caseTold' in s and 'fishGiven' in s and 'windowOpen' not in s,open_('windowOpen',s))
            if 'caseClosed' in s:
                wins+=1; continue
            moves=[k for k in steps if open_(k,s)]
            self.assertTrue(moves,s)
            for k in moves:
                t=step(s,k)
                if t not in visited:
                    visited.add(t);queue.append(t)
        self.assertGreater(wins,1)
        print('red-house states:',len(visited),'terminal states:',wins)

    def test_shop_lifecycle(self):
        s=before('chickCharcoal')
        self.assertEqual({'mouseChicks','mouseEaves'},stock(s))
        self.assertNotIn('mouseEaves',stock(step(s,'chickEaves')))
        self.assertNotIn('mouseEaves',stock(step(s,'chickCharcoal','chickDown')))
        self.assertEqual({'mouseChicks','mouseSound'},stock(before('frogWords')))
        self.assertFalse(stock(before('dogWakeLook')))
        self.assertFalse(open_('mouseRemedy',before('dogCall')))
        s=before('henRemedy')
        for remedy in ('henRemedy','chickRemedy','mouseRemedy'):
            after=step(s,remedy)
            self.assertFalse(any(open_(x,after) for x in ('henRemedy','chickRemedy','mouseRemedy')))
            self.assertTrue(open_('waterTaken',after))
        self.assertEqual({'mouseDrawing'},stock(before('chicksConfess')))
        s=before('pigeonTalk')
        self.assertEqual({'mouseEavesCorner'},stock(s));self.assertFalse(open_('pigeonTalk',before('cuihuaFeather')))
        self.assertFalse(stock(step(s,'pigeonTalk')))
        s=before('mudFeather'); self.assertEqual({'mousePit'},stock(s));self.assertFalse(stock(step(s,'mudFeather')))
        s=before('catDoor'); self.assertEqual({'mouseDoor'},stock(s));self.assertFalse(stock(step(s,'catBowl','catMarks')))
        s=before('bucketFound');self.assertEqual({'mouseBoots','paidFrog'},stock(s))
        self.assertEqual({'paidFrog'},stock(step(s,'bootsFound')))
        self.assertEqual({'paidFrog'},stock(step(s,'bucketFound')))
        self.assertFalse(stock(before('caseClosed')))
        s=step(before('caseClosed'),'caseClosed')
        self.assertEqual({'mouseLeaf','mouseAfterCrow'},stock(s))
        self.assertFalse(stock(step(s,'snailEnd','crowEnd')))
        self.assertEqual(13,len([a for a in ACTIONS if a.get('price',0)]))

    def test_all_optional_actions_reachable(self):
        # A particular choice can withdraw other options. Exercise variants across multiple runs.
        reached=set()
        for traces,rec,order in itertools.product(itertools.permutations(TRACES,2),
                                                 ('henRemedy','chickRemedy','mouseRemedy'),
                                                 (0,1,2)):
            route=route_to_cat(traces,rec)
            if order==0:route+=CASE+FREE_FISH
            if order==1:route+=FREE_FISH+CASE
            if order==2:route+=('paidFrog','frogShortcut','fishTaken','fishGiven')+CASE
            route+=FINISH
            s=frozenset()
            for k in route+(None,):
                reached.update(playable(s))
                # Add non-purchase optional prerequisites that enable later return conversations.
                skips=({'catNap'} if order==0 else {'catStone'} if order==1 else set())
                for a in ACTIONS:
                    x=a['id']
                    if a.get('optional') and not a.get('price') and x not in skips and open_(x,s):
                        reached.add(x);s=step(s,x)
                reached.update(playable(s))
                if k:s=step(s,k)
        self.assertFalse(set(BY_ID)-reached, sorted(set(BY_ID)-reached))

if __name__=='__main__': unittest.main(verbosity=2)
