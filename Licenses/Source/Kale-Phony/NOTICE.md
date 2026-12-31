# Attribution and source notices

Phony code: MIT, Copyright (c) 2025 byteowlz, see LICENSE. Applicable portable
ports/model components retain their upstream Apache 2.0 terms; see Apache-2.0.txt.

German lexicon: Michael McAuliffe and Morgan Sonderegger, German MFA dictionary
v3.0.0, March 2024, Montreal Corpus Tools. CC BY 4.0, see CC-BY-4.0.txt.
https://github.com/MontrealCorpusTools/mfa-models/tree/main/dictionary/german/mfa/v3.0.0
This dictionary has been modified. The most probable variant of each of the
143248 words was taken; 128 of these pronunciations were corrected and 12 words
were added by Phony. The reviewed corrections file german-corrections.toml lists
every change with the original phones, the new phones and the reason. Its SHA256:
0386169900c3c657dd2a538a8cb5bbb6cf9f605a6a07d45d744bcc3be0b1897e
All other entries are re-encoded losslessly. The changes are Phony's and are not
endorsed by the dictionary's authors.
This is dictionary data, not the MFA aligner/G2P model or an espeak runtime.
German neural parameters derive from the separately trained Phony G2P pilot;
source and conversion hashes are retained in the dataset card/receipts.

English source: n4ze3m/dizione 0.1.0, Apache 2.0-declared code/model data,
https://github.com/n4ze3m/dizione . CMUdict-derived pronunciations retain
LICENSE.cmudict; homograph-derived material retains LICENSE.homograph-data.
All 124926 English pronunciations are re-encoded exactly; English model matrices
remain FP32. English production phonemization is not yet enabled by this bundle.

Changes: versioned binary dictionaries and row-scaled German INT16 weight storage,
with the unchanged phone inventory and FP32 runtime kernels.
Frontend rules changed in this profile: stress after be- and ge- with 45 reviewed exceptions (phony-3xnz, phony-mnvq); the dictionary's palatal n by context and its ç for a spelled h before i written as h (phony-6dcn); weg/Weg by case, the weg- verb prefix short, ß-aware readings (phony-mnvq); German profile: spelled r kept by default where the dictionary's most probable variant drops it (Antarktis with a reviewed ʁ instead of the upstream variant's ɐ), vowel_length option (default dictionary), loanword and foreign-suffix stress by default with reviewed lexical stress entries and the round-5 rules for adverbs, compound numerals, inseparable verbs, -isch, -iv, -ar, -aner (option stress = rule for the previous stress); caller pronunciations (inline [word](/phones/) and maps).
German dictionary corrections as stated above (140 entries). Not a
universal linguistic-quality or whole-TTS/browser-device approval. No TTS weights,
personal pronunciation layers or recorded human voices are included.
