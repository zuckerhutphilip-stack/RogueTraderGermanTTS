#include "Worker.h"
#include <sherpa-onnx/c-api/c-api.h>
#include <memory>
int main(int argc,char** argv) {
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    if(argc!=2) return 1;
    SherpaOnnxOfflineTtsConfig c{};
    c.model.num_threads=4;
    c.model.provider="cpu";
    c.max_num_sentences=1;
    const std::string name=argv[1];
    if(name=="victoria"){
        auto &k=c.model.kokoro;
        k.model="model.int8.onnx"; k.tokens="tokens.txt"; k.voices="voices.bin";
        k.lang="de"; k.data_dir="espeak-ng-data";
    } else return 1;
    auto tts=SherpaOnnxCreateOfflineTts(&c);
    if (!tts) return 10;
    auto run=serve([&](Request r,const std::string &text) {
        if (r.speaker<0 || r.speaker>=SherpaOnnxOfflineTtsNumSpeakers(tts)) return Audio{};
        SherpaOnnxGenerationConfig g{};
        g.sid=r.speaker; g.speed=r.speed; g.num_steps=5; g.silence_scale=.2f;
        g.extra=R"({"lang":"de","language":"de"})";
        auto a=SherpaOnnxOfflineTtsGenerateWithConfig(tts,text.c_str(),&g,nullptr,nullptr);
        if(!a) return Audio{};
        Audio out{a->sample_rate,{}};
        if(a->samples && a->n>0) out.pcm.assign(a->samples,a->samples+a->n);
        SherpaOnnxDestroyOfflineTtsGeneratedAudio(a);
        return out;
    });
    SherpaOnnxDestroyOfflineTts(tts);
    return run;
}
