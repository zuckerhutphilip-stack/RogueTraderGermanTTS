#pragma once
#define NOMINMAX
#include <onnxruntime_cxx_api.h>
#include "Worker.h"
#include <fstream>
#include <sstream>
#include <unordered_map>
#include <random>
#include <algorithm>
#include <filesystem>
using namespace std;
using Values=vector<Ort::Value>;
struct Tokenizer {
    unordered_map<string,pair<int,float>> pieces;
    size_t width=0;
    float floor=0;
    Tokenizer(const std::filesystem::path& directory="."){
        ifstream f(directory/"vocab.tsv");
        int id; float score; string s;
        while(f>>id>>score>>s){
            pieces[s]={id,score};width=max(width,s.size());floor=min(floor,score);
        }
        if(pieces.size()<3000)throw runtime_error("vocab");
    }
    vector<int64_t> encode(const string& raw,int byteBase=4){
        string s,word;istringstream input(raw);
        while(input>>word)s+="▁"+word;
        vector<float> best(s.size()+1,-INFINITY);
        vector<size_t> prev(s.size()+1);
        vector<int> id(s.size()+1,-1);
        best[0]=0;
        for(size_t i=0;i<s.size();++i){
            if(!isfinite(best[i]))continue;
            size_t end=i+1;
            while(end<s.size() && (s[end]&192)==128)++end;
            bool single=false;
            for(size_t j=end;j<=min(s.size(),i+width);++j){
                auto p=pieces.find(s.substr(i,j-i));
                if(p==pieces.end())continue;
                if(j==end)single=true;
                float score=best[i]+p->second.second;
                if(score>best[j]){best[j]=score;prev[j]=i;id[j]=p->second.first;}
            }
            if(!single && best[i]+floor-10>best[end]){
                best[end]=best[i]+floor-10;prev[end]=i;id[end]=-1;
            }
        }
        vector<int64_t> result;
        for(size_t i=s.size();i>0;i=prev[i]){
            if(id[i]>=0)result.push_back(id[i]);
            else for(size_t j=i;j>prev[i];--j)result.push_back(byteBase+(unsigned char)s[j-1]);
        }
        reverse(result.begin(),result.end());
        return result;
    }
};
struct Net {
    Ort::Session session;
    vector<string> names;
    vector<const char*> inputs,outputs;
    Net(Ort::Env& env,Ort::SessionOptions& opt,const wchar_t* path):session(env,path,opt){
        Ort::AllocatorWithDefaultOptions allocator;
        size_t in=session.GetInputCount(),out=session.GetOutputCount();
        for(size_t i=0;i<in;++i)names.emplace_back(session.GetInputNameAllocated(i,allocator).get());
        for(size_t i=0;i<out;++i)names.emplace_back(session.GetOutputNameAllocated(i,allocator).get());
        for(size_t i=0;i<names.size();++i)(i<in?inputs:outputs).push_back(names[i].c_str());
    }
    Values run(Values& args){
        if(args.size()!=inputs.size())throw runtime_error("inputs");
        return session.Run(Ort::RunOptions{nullptr},inputs.data(),args.data(),args.size(),outputs.data(),outputs.size());
    }
};
template<class T> Ort::Value tensor(vector<int64_t> shape,T fill){
    auto t=Ort::Value::CreateTensor<T>(Ort::AllocatorWithDefaultOptions(),shape.data(),shape.size());
    size_t n=t.GetTensorTypeAndShapeInfo().GetElementCount();
    if(n)fill_n(t.template GetTensorMutableData<T>(),n,fill);
    return t;
}
