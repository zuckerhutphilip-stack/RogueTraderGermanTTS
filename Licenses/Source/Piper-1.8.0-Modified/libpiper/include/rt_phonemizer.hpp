#ifndef RT_PHONEMIZER_HPP
#define RT_PHONEMIZER_HPP
#include "piper_impl.hpp"
#include <espeak-ng/speak_lib.h>
#include <stdexcept>

// Caller holds rt_espeak_mutex. No network access.
inline std::string rt_span_phonemes(const std::string& text, const std::string& voice) {
    if (text.empty()) return {};
    if (espeak_SetVoiceByName(voice.c_str()) != EE_OK)
        throw std::runtime_error("Cannot select phonemizer language");
    const void* ptr = text.c_str();
    std::string result;
    while (ptr) {
        int term = 0;
        const char* phones = espeak_TextToPhonemesWithTerminator(&ptr, espeakCHARS_UTF8, espeakPHONEMES_IPA, &term);
        if (phones) result += phones;
        switch (term & 0x000FFFFF) {
            case CLAUSE_PERIOD: result += ". "; break;
            case CLAUSE_QUESTION: result += "? "; break;
            case CLAUSE_EXCLAMATION: result += "! "; break;
            case CLAUSE_COMMA: result += ", "; break;
            case CLAUSE_COLON: result += ": "; break;
            case CLAUSE_SEMICOLON: result += "; "; break;
        }
    }
    return result;
}
// Preserve the existing NFD representation except when an equivalent
// precomposed ich sound is required by the model's vocabulary.
inline std::string rt_model_normalize(const piper_synthesizer* synth, const std::string& phones, bool mls) {
    auto normalized = una::norm::to_nfd_utf8(phones);
    auto supported = [&](Phoneme cp) {
        auto it = synth->phoneme_id_map.find(cp);
        return it != synth->phoneme_id_map.end() && !it->second.empty() && (!mls || it->second.size() == 1);
    };
    if (supported(U'\u00e7') && (!supported(U'c') || !supported(U'\u0327'))) {
        const std::string decomposed = "c\xCC\xA7";
        const std::string composed = (!synth->rt_ramona && supported(U'c')) ? "c" : "\xC3\xA7";
        size_t pos = 0;
        while ((pos = normalized.find(decomposed, pos)) != std::string::npos) {
            normalized.replace(pos, decomposed.size(), composed);
            pos += composed.size();
        }
    }
    if (!supported(U'\u0361')) {
        auto untie = [&](Phoneme a, Phoneme b, const std::string& tied, const std::string& plain) {
            if (!supported(a) || !supported(b)) return;
            size_t pos = 0;
            while ((pos = normalized.find(tied, pos)) != std::string::npos) {
                normalized.replace(pos, tied.size(), plain);
                pos += plain.size();
            }
        };
        untie(U't', U's', "t\xCD\xA1s", "ts");
        untie(U'p', U'f', "p\xCD\xA1" "f", "pf");
        untie(U't', U'\u0283', "t\xCD\xA1\xCA\x83", "t\xCA\x83");
    }
    return normalized;
}

inline bool rt_supported_phones(const piper_synthesizer* synth, const std::string& phones, bool mls) {
    auto normalized = rt_model_normalize(synth, phones, mls);
    bool flag = false, found = false;
    for (auto cp : una::ranges::utf8_view{normalized}) {
        if (flag) { if (cp == U')') flag = false; continue; }
        if (cp == U'(') { flag = true; continue; }
        if (cp == U'^' || cp == U'_' || cp == U'$') return false;
        auto it = synth->phoneme_id_map.find(cp);
        if (it == synth->phoneme_id_map.end() || it->second.empty() || (mls && it->second.size() != 1)) return false;
        if (cp != U' ') found = true;
    }
    return found && !flag;
}
inline void rt_append_span(std::string& out, std::string part) {
    auto first = part.find_first_not_of(" \t\r\n");
    if (first == std::string::npos) return;
    part = part.substr(first, part.find_last_not_of(" \t\r\n") - first + 1);
    if (!out.empty() && out.back() != ' ' && std::string(".,!?;:").find(part.front()) == std::string::npos) out += ' ';
    out += part;
}
// Ramona only: swap German ich/ach phones in ordinary text, not explicit markers.
inline std::string rt_plain_phones(const piper_synthesizer* synth, const std::string& text) {
    auto phones = rt_span_phonemes(text, synth->espeak_voice);
    if (!synth->rt_ramona || synth->espeak_voice != "de") return phones;
    std::string out;
    bool flag = false;
    for (size_t i = 0; i < phones.size();) {
        if (phones[i] == '(') flag = true;
        if (phones[i] == ')') flag = false;
        if (!flag && phones.compare(i, 2, "\xC3\xA7") == 0) { out += 'c'; i += 2; }
        else { out += phones[i++]; }
    }
    return out;
}
// Exact IPA overrides preferred in the listening test. Existing markers take priority.
inline std::string rt_ramona_words(const std::string& text) {
    static const std::pair<const char*, const char*> rules[] = {
        {"Wasser", "v\xCB\x88" "as\xC9\x90"},
        {"m\xC3\xBCssen", "m\xCB\x88\xCA\x8Fs\xC9\x99n"},
        {"Sonne", "z\xCB\x88\xC9\x94n\xC9\x99"},
        {"Sie", "zi\xCB\x90"}, {"sie", "zi\xCB\x90"},
        {"Zeit", "ts\xCB\x88" "a\xC9\xAA" "t"},
        {"Ziel", "tsi\xCB\x90l"},
        {"Schiff", "\xCA\x83\xCB\x88\xC9\xAA" "f"},
        {"Schutz", "\xCA\x83\xCB\x88\xCA\x8Ats"}
    };
    auto word = [](unsigned char ch) { return ch >= 128 || (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_'; };
    std::string out;
    for (size_t i = 0; i < text.size();) {
        if (text.compare(i, 2, "[[") == 0) {
            auto end = text.find("]]", i+2);
            if (end == std::string::npos) { out += text.substr(i); break; }
            out += text.substr(i, end+2-i); i = end+2; continue;
        }
        bool matched = false;
        if (i == 0 || !word(text[i-1])) for (const auto& rule : rules) {
            size_t n = std::string(rule.first).size();
            if (text.compare(i,n,rule.first)==0 && (i+n==text.size() || !word(text[i+n]))) {
                out += "[[ipa:" + text.substr(i,n) + "|" + rule.second + "]]";
                i += n; matched = true; break;
            }
        }
        if (!matched) out += text[i++];
    }
    return out;
}

// Markers: [[en-gb:original]] or [[ipa:original|phonemes]].
// Only call for marked input, under the shared eSpeak mutex.
inline std::string rt_marked_phonemes(const piper_synthesizer* synth, const std::string& input, bool mls) {
    const std::string text = synth->rt_ramona ? rt_ramona_words(input) : input;
    std::string out;
    const auto& base = synth->espeak_voice;
    size_t pos = 0;
    while (pos < text.size()) {
        auto start = text.find("[[", pos);
        if (start == std::string::npos) {
            rt_append_span(out, rt_plain_phones(synth, text.substr(pos)));
            break;
        }
        rt_append_span(out, rt_plain_phones(synth, text.substr(pos, start-pos)));
        auto end = text.find("]]", start+2);
        if (end == std::string::npos) {
            rt_append_span(out, rt_plain_phones(synth, text.substr(start)));
            break;
        }
        auto body = text.substr(start+2, end-start-2);
        std::string original = body, phones;
        if (body.compare(0, sizeof("en-gb:") - 1, "en-gb:") == 0) {
            original = body.substr(sizeof("en-gb:") - 1);
            try { phones = rt_span_phonemes(original, "en"); }
            catch (const std::runtime_error&) { phones.clear(); }
        } else if (body.compare(0, 4, "ipa:") == 0) {
            auto sep = body.find('|', 4);
            original = body.substr(4, sep == std::string::npos ? sep : sep-4);
            if (sep != std::string::npos) phones = body.substr(sep+1);
            if (synth->rt_ramona && base == "de") {
                for (const std::string& from : {std::string("\xC3\xA7"), std::string("c\xCC\xA7")}) {
                    size_t at = 0;
                    while ((at = phones.find(from, at)) != std::string::npos) {
                        phones.replace(at, from.size(), "c");
                        ++at;
                    }
                }
            }
        }
        if (!rt_supported_phones(synth, phones, mls)) {
            phones = rt_span_phonemes(original, base);
        }
        rt_append_span(out, phones);
        pos = end+2;
    }
    if (espeak_SetVoiceByName(base.c_str()) != EE_OK)
        throw std::runtime_error("Cannot restore phonemizer language");
    return out;
}
#endif
