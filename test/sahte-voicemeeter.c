/* Tema değiştirme testi için sahte Voicemeeter Remote: oturum kapalıyken çağrılırsa programı düşürür. */
#include <stdio.h>
#include <stdlib.h>
#define DISA __declspec(dllexport)
static int acik = 0;
static void yaz(const char *s) { const char *d = getenv("SAHTE_VM"); FILE *f = d ? fopen(d, "a") : NULL; if (f) { fprintf(f, "%s\n", s); fclose(f); } }
static void bak(void) { if (!acik) { yaz("KAPALIYKEN CAGRI"); *(volatile int *)0 = 1; } }
DISA int VBVMR_Login(void) { acik = 1; yaz("giris"); return 0; }
DISA int VBVMR_Logout(void) { acik = 0; yaz("cikis"); return 0; }
DISA int VBVMR_MacroButton_IsDirty(void) { bak(); return 1; }
DISA int VBVMR_MacroButton_GetStatus(int n, float *v, int k) { bak(); *v = 1; return 0; }
DISA int VBVMR_MacroButton_SetStatus(int n, float v, int k) { bak(); return 0; }
