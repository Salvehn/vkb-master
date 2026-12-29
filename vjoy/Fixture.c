#define API __declspec(dllexport)
static int acquired = 0, last = -1, writes = 0, releases = 0, axis = 0, attempts = 0, mode = 0;
API int vJoyEnabled(void){return mode != 1;}
API int DriverMatch(unsigned short* dll, unsigned short* drv) {
    *dll = 0x222; *drv = mode == 2 ? 0x219 : 0x222; return *dll == *drv;
}
API int GetVJDStatus(unsigned id){
    if (acquired == id) return 0;
    if (mode == 3) return 2;
    if (mode == 4) return 3;
    if (mode == 5) return 4;
    return 1;
}
API int AcquireVJD(unsigned id){attempts++; if (mode==6 || acquired) return 0; acquired = id; return 1;}
API void RelinquishVJD(unsigned id){if (acquired==id){releases++; acquired = 0;}}
API int GetVJDAxisExist(unsigned id, unsigned usage){return mode==7 ? -10 : (usage>=48 && usage<=53);}
API int GetVJDAxisMin(unsigned id, unsigned usage, int* value) {*value=mode==8 ? -100 : 0; return 1;}
API int GetVJDAxisMax(unsigned id, unsigned usage, int* value) {*value=(mode==8 ? 50 : mode==9 ? 0 : 32767); return 1;}
API int SetAxis(int value, unsigned id, unsigned usage){
    if(!id || id!=acquired || mode==10) return 0;
    writes++; last = value; axis = usage; return 1;
}
API int Inspect(int item) {
    switch(item) {
        case 0: return acquired; case 1: return last; case 2: return writes;
        case 3: return releases; case 4: return axis; case 5: return attempts; default: return -1;
    }
}
API void Mode(int item){mode = item;}
