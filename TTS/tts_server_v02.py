"""Local Rogue Trader TTS server, 0.9.0 (continuous phonemes)."""
import io
import time
import numpy as np
import onnxruntime as ort
import json
import re
import random
import wave
from pathlib import Path
from http.server import HTTPServer, BaseHTTPRequestHandler
from piper import PiperVoice
from piper.config import SynthesisConfig
from textaufbereitung import normalize

ROOT = Path(__file__).resolve().parent
DATA = json.loads((ROOT / 'Sprecherprofile.json').read_text(encoding='utf-8-sig'))
PROFILES = {p['id']: p for p in DATA['profiles']}
MODELS = {}
PRONUNCIATION = json.loads((ROOT / "Aussprache.json").read_text(encoding="utf-8-sig"))
if not isinstance(PRONUNCIATION, dict) or any(not isinstance(k, str) or not k.strip() or not isinstance(v, str) or not v.strip() for k,v in PRONUNCIATION.items()):
    raise ValueError("Invalid Aussprache.json")

REPLACEMENTS = json.loads((ROOT / 'Ersatztexte.json').read_text(encoding='utf-8-sig'))
CATEGORIES = ['StartCombatReactionSpaceCombat', 'WinCombatReactionSpaceCombat', 'MoveOrderSpaceCombat', 'FireMacroCannonsSpaceCombat', 'LanceFireSpaceCombat', 'LaunchTorpedosSpaceCombat', 'ShieldSectionIsDownSpaceCombat', 'EnemyShieldSectionIsDownSpaceCombat', 'LowHealthSpaceCombat', 'EnemyDeathSpaceCombat', 'LowShieldSpaceCombat', 'Aggro', 'Pain', 'Death', 'Unconscious', 'LowHealth', 'CriticalHit', 'Order', 'Selected', 'CantDo', 'CheckSuccess', 'CheckFail', 'Discovery', 'ReactToPetDiscovery', 'OrderMove', 'OrderMoveExploration', 'MomentumAction', 'EnemyDeath', 'PartyMemberUnconscious', 'PsychicPhenomena', 'PerilsOfTheWarp', 'HealingAlly', 'BeingHealed', 'EnemyMassDeath', 'ThrowingGrenade', 'FriendlyFire', 'UsingCombatDrug', 'AggroQuestionHuman', 'AggroQuestionXenos', 'AggroQuestionChaos', 'AggroRaceAnswer', 'OutOfAmmo']
if len(REPLACEMENTS) != 12 or any(set(g) != set(CATEGORIES) or any(len(a) != 50 or len(set(a)) != 50 or any(not isinstance(t,str) or not t.strip() for t in a) for a in g.values()) for g in REPLACEMENTS.values()):
    raise ValueError('Invalid Ersatztexte.json')

def resolve_text(req):
    text = req.get('text', '').strip()
    if text:
        return text
    group = req.get('speech_group', 'human_neutral')
    category = req['event_category']
    if group not in REPLACEMENTS:
        group = 'human_neutral'
    text = random.choice(REPLACEMENTS[group][category])
    print(f'[ERSATZTEXT] {group} | {category} | {text}', flush=True)
    return text

ASSIGN_PATH = ROOT / 'Charakterstimmen.json'
ASSIGNMENTS = json.loads(ASSIGN_PATH.read_text(encoding='utf-8-sig')) if ASSIGN_PATH.exists() else {}
NARRATOR = 'de_DE-thorsten-high'
FIXED = {'abelard': 'de_DE-karlsson-low', 'idira': 'de_DE-lila_hokuspokus-high', 'heinrix': 'de_DE-audio_book-medium', 'solomorne': 'de_DE-jarvis-high', 'jae': 'de_DE-eva_k-x_low', 'argenta': 'de_DE-ramona-low', 'cassia': 'de_DE-kerstin-medium', 'kibellah': 'de_DE-lila_hokuspokus-high', 'pasqal': 'dii_de-DE', 'yrliet': 'de_DE-kerstin-medium', 'eogann': 'de_DE-pavoque-low', 'marazhai': 'miro_de-DE', 'ulfar': 'de_DE-jarvis-high'}
BLOCKED = {'mls_026', 'mls_013', 'mls_024'}
REVIEWED_GOOD = {'mls_017', 'mls_012', 'mls_011', 'mls_015', 'mls_020', 'mls_023', 'mls_009', 'mls_008', 'mls_004', 'mls_005', 'mls_018', 'mls_003', 'mls_007', 'mls_014'}

NAMED_NPCS = {'meister herimon', 'ravor', 'annis', 'seberian', 'magos tiberius mahla', 'theo orselio', 'inquisitor xavier calcazar', 'aishara', 'pilot raquel', 'enforcer bran', 'sergeant malgar', 'octaviana', 'stavros', 'izdrig batoshski', 'jarub', 'torra', 'vedka dunawski', 'glaito', 'magos gillenia zetta', 'meister anjelio', 'sergeant zarkov', 'ruban khroshovach', 'abel', 'arbitrator clayton', 'nomos', 'achilleas scalander', 'lucius', 'admiral saarhol', 'yart', 'enforcer klein', 'muaran', 'tanakia', 'enforcer holt', 'captain walz', 'avrilla vent', 'emelina', 'trazyn', 'tazarra', 'adeline', 'arbitrator stein', 'antonius', 'regina sauerback', 'claudius', 'juvenna von valancius', 'lord secundas', 'tarzus', 'stella', 'achilleas', 'anver', 'stella neutrona', 'kunrad voigtvir', 'chief kastaes', 'halbrandt', 'sergeant janur', 'trazyn der unendliche', 'anver cutter', 'diodas af irramon', 'enforcer sal', 'aurora', 'laria voigtvir', 'zarkov', 'enforcer hrotko', 'falco', 'theodora von valancius', 'aurelia orsellio', 'uralon der grausame', 'achilleas der folterer', 'enforcer neema', 'astartia werserian', 'arbitrator bryce', 'menas', 'theodora', 'bogul', 'bernart', 'lord inquisitor xavier calcazar'}
GOOD_NPC_VOICES = set(FIXED.values()) | {NARRATOR, "de_DE-glados-high", "de_DE-glados-turret-high"}

def assign_voice(character_id, gender='unknown', character_name=''):
    if not isinstance(character_id, str) or not character_id.strip() or len(character_id)>256:
        raise ValueError('Invalid character_id')
    if gender not in ('male', 'female', 'unknown', 'robot'):
        raise ValueError('Invalid gender')
    key = character_id.strip()
    if key == '__narrator__': return NARRATOR
    name = (character_name or (key[5:] if key.startswith('NAME:') else '')).strip().casefold()
    fixed = FIXED.get(name)
    if fixed is None:
        matches = {v for n,v in FIXED.items() if re.search(r'(?<!\w)'+re.escape(n)+r'(?!\w)', name)}
        if len(matches)==1: fixed = matches.pop()
    if fixed and (gender == 'unknown' or PROFILES[fixed]['gender_hint'] in (gender, 'robot')):
        chosen = fixed
    else:
        candidates = [p['id'] for p in PROFILES.values() if p['id'].startswith('mls_') and p['id'] not in BLOCKED and p['gender_hint']==gender]
        if name in NAMED_NPCS and gender in ('male', 'female'):
            premium = [p['id'] for p in PROFILES.values() if p['id'] in GOOD_NPC_VOICES and p['gender_hint'] == gender]
            if premium:
                candidates = premium
        if gender == 'robot':
            candidates = ['de_DE-glados-high','dii_de-DE','de_DE-glados-turret-high']
        if not candidates:
            candidates = [p['id'] for p in PROFILES.values() if p['id'] != NARRATOR and p['gender_hint']==gender and p['id'] not in BLOCKED]
        if not candidates: raise ValueError('No matching profiles')
        previous = ASSIGNMENTS.get(key)
        if previous in candidates: return previous
        preferred = [p for p in candidates if p in REVIEWED_GOOD] or candidates
        chosen = min(preferred, key=lambda x: (list(ASSIGNMENTS.values()).count(x), x))
    if ASSIGNMENTS.get(key) == chosen: return chosen
    updated = dict(ASSIGNMENTS, **{key:chosen})
    tmp = ASSIGN_PATH.with_suffix('.tmp')
    tmp.write_text(json.dumps(updated, ensure_ascii=False, indent=2), encoding='utf-8')
    tmp.replace(ASSIGN_PATH)
    ASSIGNMENTS[key] = chosen
    print(f'Assigned: {key} | {character_name} -> {chosen}', flush=True)
    return chosen

def select_voice(profile_id, text, emotion=None):
    p = PROFILES[profile_id]
    variant = p.get('emotion_variants', {}).get(emotion, p)
    return p['id'], variant['model'], variant['speaker_id']

def continuous_phonemizer(original):
    def phonemize(text):
        groups = [g for g in original(text) if g]
        if not groups:
            return []
        merged = list(groups[0])
        for group in groups[1:]:
            if merged[-1] != ' ' and group[0] != ' ':
                merged.append(' ')
            merged.extend(group)
        print(f'[TTS-PHONEMES] {len(groups)} -> 1', flush=True)
        return [merged]
    return phonemize

MLS_SESSION = None

def synthesize_mls(voice, text, speaker, wav, speed=1.0):
    global MLS_SESSION
    if MLS_SESSION is None:
        MLS_SESSION = ort.InferenceSession(str(ROOT / 'voices' / 'de_DE-mls-medium_duration.onnx'), providers=['CPUExecutionProvider'])
    target = [p for g in voice.phonemize(text) for p in g]
    if not target:
        raise ValueError('No phonemes')
    filler = [p for g in voice.phonemize('Wir werden den Imperator niemals verraten.') for p in g]
    sep = [' ', '.', ' ']
    short = sum(any(c.isalpha() for c in p) for p in target) < 47
    prefix = filler + sep if short else []
    body = prefix + target + sep + filler
    ids = voice.phonemes_to_ids(body)
    expected = [1, 0]
    for p in body:
        mapped = voice.config.phoneme_id_map[p]
        if len(mapped) != 1:
            raise ValueError('Unexpected phoneme mapping')
        expected.extend([mapped[0], 0])
    expected.append(2)
    if list(ids) != expected:
        raise ValueError('Unexpected phoneme ID layout')
    first = 2 + 2 * len(prefix)
    end = first + 2 * len(target)
    sr, hop = voice.config.sample_rate, voice.config.hop_length
    factors = np.ones((1, 1, len(ids)), np.float32)
    factors[:, :, first:end] = 1.25 / speed
    override = np.full_like(factors, -1)
    markers = [end + 2]
    if short:
        markers.append(2 + 2 * (len(filler) + 1))
    for k in markers:
        if ids[k] != voice.config.phoneme_id_map['.'][0]:
            raise ValueError('Unexpected marker')
        override[:, :, k] = round(1.5 * sr / hop)
    started = time.perf_counter()
    audio, duration = MLS_SESSION.run(['output', 'w_ceil'], {
        'input': np.array([ids], np.int64),
        'input_lengths': np.array([len(ids)], np.int64),
        'scales': np.array([.667, 1, .8], np.float32),
        'sid': np.array([speaker], np.int64),
        'test_factor': factors, 'test_override': override})
    audio, duration = audio.reshape(-1), duration.reshape(-1)
    if len(duration) != len(ids) or not np.all(np.isfinite(duration)) or not np.all(duration >= 0) or not np.all(duration == np.floor(duration)):
        raise ValueError('Invalid alignment')
    edges = np.r_[0, np.cumsum(duration.astype(np.int64)) * hop]
    if edges[-1] != len(audio) or not np.all(np.isfinite(audio)):
        raise ValueError('Invalid audio alignment')
    margin = round(.04 * sr)
    start = max(0, int(edges[first]) - margin) if short else 0
    stop = min(len(audio), int(edges[end]) + margin)
    if stop <= start:
        raise ValueError('Empty dialogue')
    audio = audio[start:stop]
    audio = audio / max(float(np.max(np.abs(audio))), 1e-8) * .95
    wav.setnchannels(1); wav.setsampwidth(2); wav.setframerate(sr)
    wav.writeframes(np.round(np.clip(audio, -1, 1) * 32767).astype('<i2').tobytes())
    print(f'[MLS-CUT] speaker={speaker} short={short} audio={len(audio)/sr:.3f}s inference={time.perf_counter()-started:.3f}s', flush=True)

def synthesize(text, profile_id, emotion=None, speed=1.0):
    original = text
    text = normalize(text, PRONUNCIATION)
    if text != original:
        print(f"[TTS-TEXT] {original} -> {text}", flush=True)
    actual, model, speaker = select_voice(profile_id, text, emotion)
    if model not in MODELS:
        print('Loading:', model, flush=True)
        voice = PiperVoice.load(ROOT / 'voices' / model, use_cuda=False)
        voice.phonemize = continuous_phonemizer(voice.phonemize)
        MODELS[model] = voice
    buf = io.BytesIO()
    with wave.open(buf, 'wb') as wav:
        if model == "de_DE-mls-medium.onnx":
            synthesize_mls(MODELS[model], text, speaker, wav, speed)
        else:
            MODELS[model].synthesize_wav(text, wav, syn_config=SynthesisConfig(speaker_id=speaker, length_scale=None if speed == 1.0 else MODELS[model].config.length_scale / speed))
    print(f'TTS: {profile_id} -> {actual}, speaker {speaker}', flush=True)
    return buf.getvalue(), actual

class Handler(BaseHTTPRequestHandler):
    def reply(self, status, body, content_type='application/json', actual=None):
        self.send_response(status)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(body)))
        if actual: self.send_header('X-TTS-Profile', actual)
        self.end_headers()
        self.wfile.write(body)

    def json_reply(self, status, obj):
        self.reply(status, json.dumps(obj, ensure_ascii=False).encode('utf-8'))

    def do_GET(self):
        if self.path == '/assignments':
            self.json_reply(200, ASSIGNMENTS)
        elif self.path == '/health':
            self.json_reply(200, {'status':'ok','profiles':len(PROFILES),'loaded_models':len(MODELS),'replacement_groups':len(REPLACEMENTS),'replacement_categories':len(CATEGORIES),'replacement_texts':sum(len(a) for g in REPLACEMENTS.values() for a in g.values())})
        else: self.json_reply(404, {'error':'Unknown endpoint'})

    def do_POST(self):
        if self.path != '/synthesize':
            self.json_reply(404, {'error':'Unknown endpoint'}); return
        try:
            n = int(self.headers.get('Content-Length', '0'))
            if not 0 < n <= 100000: raise ValueError('Invalid request size')
            req = json.loads(self.rfile.read(n).decode('utf-8'))
            text = resolve_text(req)
            if not text or len(text)>10000: raise ValueError('Invalid text length')
            profile = req.get('profile_id')
            if profile is None:
                profile = assign_voice(req['character_id'], req.get('gender', 'unknown'), req.get('character_name', ''))
            if profile not in PROFILES: raise ValueError('Unknown profile')
        except (ValueError, KeyError, TypeError, AttributeError) as e:
            self.json_reply(400, {'error':str(e)}); return
        try:
            speed = float(req.get('speed', 1.0))
            if not 0.6 <= speed <= 1.5: raise ValueError('Invalid speed')
            audio, actual = synthesize(text, profile, req.get('emotion'), speed)
        except Exception as e:
            print('TTS ERROR:', repr(e), flush=True)
            self.json_reply(500, {'error':str(e)}); return
        self.reply(200, audio, 'audio/wav', actual)

if __name__ == '__main__':
    missing = {v['model'] for p in PROFILES.values() for v in [p, *p.get('emotion_variants', {}).values()] if not (ROOT/'voices'/v['model']).is_file() or not (ROOT/'voices'/(v['model']+'.json')).is_file()}
    if missing: raise SystemExit('Missing model or config: '+', '.join(sorted(missing)))
    if not (ROOT / 'voices' / 'de_DE-mls-medium_duration.onnx').is_file():
        raise SystemExit('Missing MLS duration model')
    with HTTPServer(('127.0.0.1', 8765), Handler) as server:
        print(f'German TTS ready (0.9.0): {len(PROFILES)} profiles | http://127.0.0.1:8765', flush=True)
        try: server.serve_forever()
        except KeyboardInterrupt: print('Server stopped.')
