#include "KaleRuntime.h"
int main() {
    SetErrorMode(SEM_FAILCRITICALERRORS|SEM_NOGPFAULTERRORBOX);
    try {
        at::set_num_threads(2);
        KaleRuntime runtime(std::filesystem::current_path().c_str());
        return serve([&](Request r,const string& text) {
            torch::NoGradGuard guard;
            return runtime.generate(r,text);
        });
    } catch(const std::exception& e){std::cerr<<e.what();return 10;}
}
