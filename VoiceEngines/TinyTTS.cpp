#include "TinyTtsRuntime.h"
int main() {
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    try {
        TinyRuntime runtime(std::filesystem::current_path().c_str());
        return serve([&](Request r,const string& text){return runtime.generate(r,text);});
    } catch(const std::exception& e){std::cerr<<e.what();return 10;}
}
