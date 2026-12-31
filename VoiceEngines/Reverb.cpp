#include <memory>
#include "audiocpp.h"
#include "Worker.h"
static void check(audiocpp_status status){
    if(status){
        const char* message=audiocpp_last_error();
        throw std::runtime_error(message?message:"audio.cpp");
    }
}
int main(){
    try{
        audiocpp_registry* reg=nullptr;
        check(audiocpp_registry_create(nullptr,&reg));
        std::unique_ptr<audiocpp_registry,decltype(&audiocpp_registry_free)> registry(reg,audiocpp_registry_free);
        audiocpp_model_config config{};
        config.family_hint="reverb";
        audiocpp_model* model=nullptr;
        check(audiocpp_model_load(reg,"model.gguf",&config,nullptr,&model));
        std::unique_ptr<audiocpp_model,decltype(&audiocpp_model_free)> owner(model,audiocpp_model_free);
        audiocpp_session* session=nullptr;
        audiocpp_backend_config device{"vulkan",0,4};
        check(audiocpp_session_create(model,"tts","offline",&device,nullptr,&session));
        std::unique_ptr<audiocpp_session,decltype(&audiocpp_session_free)> active(session,audiocpp_session_free);
        return serve([&](Request r,const std::string& text){
            if(r.speaker<0||r.speaker>1)throw std::runtime_error("Reverb speaker");
            std::unique_ptr<audiocpp_request,decltype(&audiocpp_request_free)> request(audiocpp_request_create(),audiocpp_request_free);
            check(audiocpp_request_set_text(request.get(),text.c_str(),"de"));
            check(audiocpp_request_set_option(request.get(),"voice_id",r.speaker?"de_male_standard":"de_female_standard"));
            audiocpp_result* result=nullptr;
            check(audiocpp_session_run(session,request.get(),&result));
            std::unique_ptr<audiocpp_result,decltype(&audiocpp_result_free)> output(result,audiocpp_result_free);
            const float* pcm=nullptr;
            size_t frames=0;
            int rate=0,channels=0;
            check(audiocpp_result_audio(result,&pcm,&frames,&rate,&channels));
            if(channels!=1 || !pcm || !frames || frames>90*48000)throw std::runtime_error("Reverb output");
            return Audio{rate,{pcm,pcm+frames}};
        });
    }catch(const std::exception& e){std::cerr<<e.what()<<std::endl;return 10;}
}
