#include <torch/script.h>
#include <ATen/Parallel.h>
#include "Phonemes.h"
using namespace std;
int main(){
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    try {
        at::set_num_threads(3);
        torch::NoGradGuard guard;
        auto model=torch::jit::load("akin.pt");
        model.eval();
        GermanIpa ipa;
        unordered_map<string,int> vocab;
        ifstream file("akin.tsv");string line;
        while(getline(file,line)){
            auto tab=line.find('\t');
            if(tab!=string::npos)vocab.emplace(line.substr(0,tab),stoi(line.substr(tab+1)));
        }
        if(!vocab.count("ʏ"))vocab["ʏ"]=vocab.at("y");
        return serve([&](Request r,const string& text){
            if(r.speaker<0 || r.speaker>2)return Audio{};
            vector<int64_t> ids{0};
            for(size_t start=0;start<text.size();){
                auto end=text.find_first_of(",.?!;:",start);
                if(end==string::npos)end=text.size();
                if(end>start){
                    if(start)ids.push_back(vocab.at(" "));
                    auto s=ipa.read(text.substr(start,end-start));
                    for(size_t i=0;i<s.size();){
                        size_t j=i+1;
                        while(j<s.size()&&(s[j]&192)==128)++j;
                        auto unit=s.substr(i,j-i);
                        if(vocab.count(unit))ids.push_back(vocab.at(unit));
                        i=j;
                    }
                }
                if(end<text.size())ids.push_back(vocab.at(text.substr(end,1)));
                start=end+1;
            }
            if(ids.size()<2||ids.size()>509)return Audio{};
            ids.push_back(0);
            torch::manual_seed(20260916);
            auto mono=model.forward({torch::tensor(ids).unsqueeze(0),torch::tensor({int64_t(r.speaker)},torch::kInt64)}).toTensor().contiguous();
            auto p=mono.data_ptr<float>();
            return Audio{24000,vector<float>(p,p+mono.numel())};
        });
    }catch(const exception& e){cerr<<e.what();return 10;}
}
