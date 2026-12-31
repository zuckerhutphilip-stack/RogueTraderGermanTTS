#pragma once
#include <onnxruntime_cxx_api.h>
#include "OnnxFrontends.h"
#include <random>
#include <mutex>
struct OnnxBase {
    Ort::Env env{ORT_LOGGING_LEVEL_WARNING,"RogueTraderGermanTTS"};
    Ort::SessionOptions options;
    unique_ptr<Ort::Session> session;
    Ort::MemoryInfo memory=Ort::MemoryInfo::CreateCpu(OrtArenaAllocator,OrtMemTypeDefault);
    vector<float> audio;
    mutex gate;
    OnnxBase(const wchar_t* dir,const wchar_t* model) {
        options.SetIntraOpNumThreads(2);
        options.SetGraphOptimizationLevel(GraphOptimizationLevel::ORT_ENABLE_ALL);
        session=make_unique<Ort::Session>(env,(filesystem::path(dir)/model).c_str(),options);
    }
    void read(Ort::Value& value) {
        auto n=value.GetTensorTypeAndShapeInfo().GetElementCount();
        if(n==0||n>24000*90)throw runtime_error("audio length");
        const float* p=value.GetTensorData<float>();
        for(size_t i=0;i<n;i++)if(!isfinite(p[i]))throw runtime_error("nonfinite audio");
        audio.assign(p,p+n);
    }
};
#define API extern "C" __declspec(dllexport)