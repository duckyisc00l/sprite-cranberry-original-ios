// iPhone port: the main menu's Exit button closes the app (iOS ignores Application.Quit).
#include <stdlib.h>
extern "C" void ThirstiestExitApp() { exit(0); }
