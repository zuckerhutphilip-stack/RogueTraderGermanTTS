#include "piper.h"
#include "piper_impl.hpp"

#define LIBESPEAK_NG_EXPORT
#include <espeak-ng/speak_lib.h>
#include "rt_phonemizer.hpp"
#include <string>
#include <exception>
#include <vector>

extern "C" EXPORT_SYMBOL int rt_phonemize(
    piper_synthesizer* synth,
    const char* text,
    const char32_t** output,
    size_t* count)
{
    rt_clear_error();
    if (!output || !count)
        { rt_set_error("Invalid MLS input or phonemization"); return -1; }

    *output = nullptr;
    *count = 0;

    if (!synth || !text || !*text)
        { rt_set_error("Invalid MLS input or phonemization"); return -1; }

    try
    {
        if (synth->phoneme_type != PhonemeType::Espeak)
            { rt_set_error("Invalid MLS input or phonemization"); return -1; }

        std::lock_guard<std::mutex> espeak_lock(rt_espeak_mutex);

        if (espeak_SetVoiceByName(
                synth->espeak_voice.c_str()) != EE_OK)
            { rt_set_error("Invalid MLS input or phonemization"); return -1; }

        std::vector<std::string> groups;
        std::string current;

        if (std::string(text).find("[[") != std::string::npos) {
            groups.push_back(rt_marked_phonemes(synth, text, true));
        } else {

        const void* text_ptr = text;

        while (text_ptr != nullptr)
        {
            int terminator = 0;

            const char* phonemes =
                espeak_TextToPhonemesWithTerminator(
                    &text_ptr,
                    espeakCHARS_AUTO,
                    espeakPHONEMES_IPA,
                    &terminator);

            if (phonemes)
                current += phonemes;

            terminator &= 0x000FFFFF;

            switch (terminator)
            {
                case CLAUSE_PERIOD:
                    current += ".";
                    break;

                case CLAUSE_QUESTION:
                    current += "?";
                    break;

                case CLAUSE_EXCLAMATION:
                    current += "!";
                    break;

                case CLAUSE_COMMA:
                    current += ", ";
                    break;

                case CLAUSE_COLON:
                    current += ": ";
                    break;

                case CLAUSE_SEMICOLON:
                    current += "; ";
                    break;
            }

            if ((terminator & CLAUSE_TYPE_SENTENCE)
                == CLAUSE_TYPE_SENTENCE)
            {
                if (!current.empty())
                    groups.push_back(current);

                current.clear();
            }
        }

        if (!current.empty())
            groups.push_back(current);

        }

        synth->chunk_phonemes.clear();

        for (const auto& group : groups)
        {
            auto normalized =
                rt_model_normalize(synth, group, true);

            std::vector<Phoneme> cleaned;
            bool in_flag = false;

            for (auto cp :
                 una::ranges::utf8_view{normalized})
            {
                if (in_flag)
                {
                    if (cp == U')')
                        in_flag = false;

                    continue;
                }

                if (cp == U'(')
                {
                    in_flag = true;
                    continue;
                }

                cleaned.push_back(cp);
            }

            if (cleaned.empty())
                continue;

            if (!synth->chunk_phonemes.empty() &&
                synth->chunk_phonemes.back() != U' ' &&
                cleaned.front() != U' ')
            {
                synth->chunk_phonemes.push_back(U' ');
            }

            synth->chunk_phonemes.insert(
                synth->chunk_phonemes.end(),
                cleaned.begin(),
                cleaned.end());
        }

        if (synth->chunk_phonemes.empty())
            { rt_set_error("Invalid MLS input or phonemization"); return -1; }

        *output = synth->chunk_phonemes.data();
        *count = synth->chunk_phonemes.size();

        return 0;
    }
    catch (const std::exception& ex)
    {
        rt_set_error(ex.what());
        return -1;
    }
    catch (...)
    {
        { rt_set_error("Invalid MLS input or phonemization"); return -1; }
    }
}

#include <algorithm>
#include <cmath>
#include <stdexcept>
#include <array>

extern "C" EXPORT_SYMBOL int rt_synthesize_mls(
    piper_synthesizer* synth,
    const char* text,
    int speaker,
    float speed,
    const float** output,
    size_t* count,
    int* sample_rate)
{
    rt_clear_error();
    if (!output || !count || !sample_rate)
        { rt_set_error("Invalid MLS input or phonemization"); return -1; }

    *output = nullptr;
    *count = 0;
    *sample_rate = 0;

    if (!synth || !text || !*text || !synth->session)
        { rt_set_error("Invalid MLS input or phonemization"); return -1; }

    try
    {
        if (!std::isfinite(speed) ||
            speed < 0.6f || speed > 1.5f)
            { rt_set_error("Invalid MLS speaker or speed"); return -2; }

        if (speaker < 0 || speaker >= synth->num_speakers)
            { rt_set_error("Invalid MLS speaker or speed"); return -2; }

        auto phonemize = [&](const char* value)
        {
            const char32_t* ptr = nullptr;
            size_t length = 0;

            if (rt_phonemize(synth, value, &ptr, &length) != 0 ||
                !ptr || length == 0)
                throw std::runtime_error("Phonemization failed");

            return std::vector<Phoneme>(ptr, ptr + length);
        };

        const auto target = phonemize(text);

        const auto filler = phonemize(
            "Wir werden den Imperator niemals verraten.");

        const std::vector<Phoneme> separator = {
            U' ', U'.', U' '
        };

        size_t letters = 0;

        for (auto cp : target)
        {
            if (una::codepoint::prop(cp).General_Category_L())
                ++letters;
        }

        const bool short_text = letters < 47;

        std::vector<Phoneme> body;

        auto append = [&](const std::vector<Phoneme>& part)
        {
            body.insert(body.end(), part.begin(), part.end());
        };

        if (short_text)
        {
            append(filler);
            append(separator);
        }

        const size_t prefix_size = body.size();

        append(target);
        append(separator);
        append(filler);

        auto mapped_id = [&](Phoneme cp) -> int64_t
        {
            auto it = synth->phoneme_id_map.find(cp);

            if (it == synth->phoneme_id_map.end() ||
                it->second.size() != 1)
                throw std::runtime_error("Invalid phoneme mapping");

            return it->second[0];
        };

        if (mapped_id(U'^') != 1 ||
            mapped_id(U'_') != 0 ||
            mapped_id(U'$') != 2)
            { rt_set_error("Invalid MLS model configuration"); return -3; }

        std::vector<int64_t> ids = {1, 0};

        for (auto cp : body)
        {
            ids.push_back(mapped_id(cp));
            ids.push_back(0);
        }

        ids.push_back(2);

        const size_t first = 2 + 2 * prefix_size;
        const size_t end = first + 2 * target.size();

        const int sr = synth->sample_rate;
        const int hop = synth->hop_length;

        if (sr <= 0 || hop <= 0)
            { rt_set_error("Invalid MLS model configuration"); return -3; }

        std::vector<float> factors(ids.size(), 1.0f);
        std::vector<float> overrides(ids.size(), -1.0f);

        for (size_t i = first; i < end; ++i)
            factors[i] = 1.25f / (speed * 1.5f);

        const float pause = static_cast<float>(
            std::round(1.5 * sr / hop));

        auto set_marker = [&](size_t index)
        {
            if (index >= ids.size() ||
                ids[index] != mapped_id(U'.'))
                throw std::runtime_error("Invalid marker");

            overrides[index] = pause;
        };

        set_marker(end + 2);

        if (short_text)
            set_marker(2 + 2 * (filler.size() + 1));

        int64_t length = static_cast<int64_t>(ids.size());
        int64_t sid = speaker;

        std::array<float, 3> scales = {
            0.667f, 1.0f, 0.8f
        };

        std::array<int64_t, 2> input_shape = {1, length};
        std::array<int64_t, 1> single_shape = {1};
        std::array<int64_t, 1> scales_shape = {3};
        std::array<int64_t, 3> factor_shape = {1, 1, length};

        auto memory = Ort::MemoryInfo::CreateCpu(
            OrtArenaAllocator, OrtMemTypeDefault);

        std::vector<Ort::Value> inputs;

        inputs.push_back(Ort::Value::CreateTensor<int64_t>(
            memory, ids.data(), ids.size(),
            input_shape.data(), input_shape.size()));

        inputs.push_back(Ort::Value::CreateTensor<int64_t>(
            memory, &length, 1,
            single_shape.data(), single_shape.size()));

        inputs.push_back(Ort::Value::CreateTensor<float>(
            memory, scales.data(), scales.size(),
            scales_shape.data(), scales_shape.size()));

        inputs.push_back(Ort::Value::CreateTensor<int64_t>(
            memory, &sid, 1,
            single_shape.data(), single_shape.size()));

        inputs.push_back(Ort::Value::CreateTensor<float>(
            memory, factors.data(), factors.size(),
            factor_shape.data(), factor_shape.size()));

        inputs.push_back(Ort::Value::CreateTensor<float>(
            memory, overrides.data(), overrides.size(),
            factor_shape.data(), factor_shape.size()));

        const char* input_names[] = {
            "input",
            "input_lengths",
            "scales",
            "sid",
            "test_factor",
            "test_override"
        };

        const char* output_names[] = {
            "output",
            "w_ceil"
        };

        auto results = synth->session->Run(
            Ort::RunOptions{nullptr},
            input_names,
            inputs.data(),
            inputs.size(),
            output_names,
            2);

        if (results.size() != 2 || !results[0].IsTensor() || !results[1].IsTensor() ||
            results[0].GetTensorTypeAndShapeInfo().GetElementType() != ONNX_TENSOR_ELEMENT_DATA_TYPE_FLOAT ||
            results[1].GetTensorTypeAndShapeInfo().GetElementType() != ONNX_TENSOR_ELEMENT_DATA_TYPE_FLOAT)
            { rt_set_error("Invalid MLS output tensors"); return -4; }

        const size_t audio_count =
            results[0].GetTensorTypeAndShapeInfo()
                .GetElementCount();

        const size_t duration_count =
            results[1].GetTensorTypeAndShapeInfo()
                .GetElementCount();

        const float* audio =
            results[0].GetTensorData<float>();

        const float* durations =
            results[1].GetTensorData<float>();

        if (duration_count != ids.size() || audio_count == 0)
            { rt_set_error("Invalid MLS audio or duration data"); return -5; }

        std::vector<size_t> edges(ids.size() + 1, 0);

        for (size_t i = 0; i < duration_count; ++i)
        {
            const double d = durations[i];

            if (!std::isfinite(d) ||
                d < 0 ||
                d != std::floor(d))
                { rt_set_error("Invalid MLS audio or duration data"); return -5; }

            const size_t remaining = audio_count - edges[i];

            if (d > static_cast<double>(remaining / hop))
                { rt_set_error("Invalid MLS audio or duration data"); return -5; }

            edges[i + 1] = edges[i] +
                static_cast<size_t>(d) * hop;
        }

        if (edges.back() != audio_count)
            { rt_set_error("Invalid MLS audio or duration data"); return -5; }

        for (size_t i = 0; i < audio_count; ++i)
        {
            if (!std::isfinite(audio[i]))
                { rt_set_error("Invalid MLS audio or duration data"); return -5; }
        }

        const size_t margin = static_cast<size_t>(
            std::round(0.04 * sr));

        size_t start = 0;

        if (short_text && edges[first] > margin)
            start = edges[first] - margin;

        const size_t stop = edges[end] +
            std::min(margin, audio_count - edges[end]);

        if (stop <= start)
            { rt_set_error("Empty MLS audio segment"); return -6; }

        synth->chunk_samples.assign(
            audio + start,
            audio + stop);

        float peak = 0.0f;

        for (float sample : synth->chunk_samples)
            peak = std::max(peak, std::abs(sample));

        const float divisor = std::max(peak, 1e-8f);

        for (float& sample : synth->chunk_samples)
            sample = (sample / divisor) * 0.95f;

        *output = synth->chunk_samples.data();
        *count = synth->chunk_samples.size();
        *sample_rate = sr;

        return 0;
    }
    catch (const std::exception& ex)
    {
        rt_set_error(ex.what());
        return -7;
    }
    catch (...)
    {
        { rt_set_error("Unknown MLS exception"); return -7; }
    }
}