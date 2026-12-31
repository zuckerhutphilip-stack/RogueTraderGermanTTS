#pragma once
#include <torch/script.h>
#include <ATen/Parallel.h>
#include "Phonemes.h"
#include <fstream>
#include <mutex>
using namespace std;
inline GermanIpa& kaleIpa(const wchar_t* directory) {
    static GermanIpa ipa(directory);
    return ipa;
}
struct KaleRuntime {
    torch::jit::Module model;
    GermanIpa& ipa;
    unordered_map<string,int> vocab;
    explicit KaleRuntime(const wchar_t* directory):
        model(torch::jit::load((filesystem::path(directory)/"kale.pt").string())),
        ipa(kaleIpa(directory)) {
        model.eval();
        ifstream file(filesystem::path(directory)/"symbols.tsv"); string line;
        while(getline(file,line)) {
            auto tab=line.find('\t');
            vocab.emplace(line.substr(0,tab),stoi(line.substr(tab+1)));
        }
        vocab["ɔø"]=vocab.at("ɔɪ");
    }
    Audio generate(Request r,const string& text) {

            if(r.speaker<0 || r.speaker>3)return Audio{};
            vector<int64_t> ids;
            if(text.rfind("#ids:",0)==0) {
                istringstream tokens(text.substr(5)); string token;
                while(getline(tokens,token,',')) {
                    if(token.empty() || token.size()>3 || token.find_first_not_of("0123456789")!=string::npos)return Audio{};
                    int id=stoi(token);
                    if(id<0 || id>177 || ids.size()>=510)return Audio{};
                    ids.push_back(id);
                }
                if(ids.size()<3 || ids.front()!=0 || ids.back()!=0)return Audio{};
            } else {
            ids.push_back(0);
            for(size_t start=0;start<text.size();){
                auto end=text.find_first_of(",.?!;:",start);
                if(end==string::npos)end=text.size();
                if(end>start){
                    istringstream words(ipa.read(text.substr(start,end-start),'_'));
                    string word;
                    while(words>>word){
                        if(ids.size()>1)ids.push_back(16);
                        istringstream parts(word);string unit;
                        while(getline(parts,unit,'_')){
                            if(unit.empty())continue;
                            if(unit.find("ˈ")==0||unit.find("ˌ")==0){
                                ids.push_back(vocab.at(unit.substr(0,2))); unit.erase(0,2);
                            }
                            if(vocab.count(unit))ids.push_back(vocab.at(unit));
                            else if(unit=="r")ids.push_back(vocab.at("ʁ"));
                            else
                            {
                                // eSpeak sometimes returns a vowel and length mark
                                // as one unit. Preserve both when the vocabulary
                                // contains their individual symbols.
                                vector<int> fallback;
                                for(size_t i=0;i<unit.size();)
                                {
                                    size_t j=i+1;
                                    while(j<unit.size() && (unit[j]&0xc0)==0x80)++j;
                                    auto part=unit.substr(i,j-i);
                                    if(part=="r")part="ʁ";
                                    if(vocab.count(part))fallback.push_back(vocab.at(part));
                                    i=j;
                                }
                                ids.insert(ids.end(),fallback.begin(),fallback.end());
                            }
                        }
                    }
                }
                if(end<text.size())ids.push_back(vocab.at(text.substr(end,1)));
                start=end+1;
            }
            if(ids.size()<2||ids.size()>510)return Audio{};
            ids.push_back(0);
            }
            torch::manual_seed(20261120);
            auto mono=model.forward({torch::tensor(ids).unsqueeze(0),torch::tensor({int64_t(r.speaker)},torch::kInt64)}).toTensor().contiguous();
            auto p=mono.data_ptr<float>();
            return Audio{24000,vector<float>(p,p+mono.numel())};

    }
};
