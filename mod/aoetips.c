// AoE-HD Tips mod — proxy cho data\dsound.dll
// - Chuyển tiếp mọi hàm DirectSound sang data\dsound_o.dll (file gốc đã đổi tên).
// - Bắt DirectDrawCreate của game, hook primary surface, vẽ chữ tips trực tiếp
//   vào khung hình của game (giống thông tin F11).
// - Nội dung: <thư mục game>\aoe_tips.txt ; cấu hình: aoe_tips.ini
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <wchar.h>

/* ====================================================================== */
/*  1. Chuyển tiếp DirectSound                                             */
/* ====================================================================== */
static wchar_t g_dataDir[MAX_PATH], g_gameDir[MAX_PATH];
static HMODULE g_self, g_real;
void *g_fn[12];
static const char *g_names[12] = {
    "DirectSoundCreate", "DirectSoundEnumerateA", "DirectSoundEnumerateW", "DllCanUnloadNow",
    "DllGetClassObject", "DirectSoundCaptureCreate", "DirectSoundCaptureEnumerateA",
    "DirectSoundCaptureEnumerateW", "GetDeviceID", "DirectSoundFullDuplexCreate",
    "DirectSoundCreate8", "DirectSoundCaptureCreate8"};

void resolve_all(void)
{
    if (!g_real) {
        wchar_t p[MAX_PATH];
        swprintf(p, MAX_PATH, L"%ls\\dsound_o.dll", g_dataDir);
        g_real = LoadLibraryW(p);
        if (!g_real) { // dự phòng: dsound hệ thống
            GetSystemDirectoryW(p, MAX_PATH);
            wcscat(p, L"\\dsound.dll");
            g_real = LoadLibraryW(p);
        }
    }
    for (int i = 0; i < 12; i++)
        if (!g_fn[i] && g_real) g_fn[i] = (void *)GetProcAddress(g_real, g_names[i]);
}

#define STUB(name, i)                                                        \
    __attribute__((naked)) void name(void)                                   \
    {                                                                        \
        __asm__ volatile("cmpl $0, %0\n\t"                                   \
                         "jne 1f\n\t"                                        \
                         "pushal\n\t"                                        \
                         "movl %1, %%eax\n\t"                                \
                         "call *%%eax\n\t"                                   \
                         "popal\n"                                           \
                         "1:\n\t"                                            \
                         "jmp *%0\n" ::"m"(g_fn[i]), "i"(resolve_all));      \
    }
STUB(DirectSoundCreate, 0)
STUB(DirectSoundEnumerateA, 1)
STUB(DirectSoundEnumerateW, 2)
STUB(DllCanUnloadNow, 3)
STUB(DllGetClassObject, 4)
STUB(DirectSoundCaptureCreate, 5)
STUB(DirectSoundCaptureEnumerateA, 6)
STUB(DirectSoundCaptureEnumerateW, 7)
STUB(GetDeviceID, 8)
STUB(DirectSoundFullDuplexCreate, 9)
STUB(DirectSoundCreate8, 10)
STUB(DirectSoundCaptureCreate8, 11)

/* ====================================================================== */
/*  2. Log                                                                 */
/* ====================================================================== */
static void logf_(const char *fmt, ...)
{
    wchar_t p[MAX_PATH];
    swprintf(p, MAX_PATH, L"%ls\\aoe_tips.log", g_gameDir);
    FILE *f = _wfopen(p, L"a");
    if (!f) return;
    SYSTEMTIME t; GetLocalTime(&t);
    fprintf(f, "%02d:%02d:%02d ", t.wHour, t.wMinute, t.wSecond);
    va_list a; va_start(a, fmt); vfprintf(f, fmt, a); va_end(a);
    fputc('\n', f);
    fclose(f);
}

/* ====================================================================== */
/*  3. Đọc trạng thái game (địa chỉ lấy từ EMPIRESX.EXE bản HD)            */
/* ====================================================================== */
//  [0x588138+0xc]        = panel (màn hình) hiện tại; panel+0x1c = tên
//  vtable 0x54b7f0       = "Game Screen" (đang trong trận)
//  [0x585e88]            = đối tượng game; game+0x3f4 = world
//  world+0x3c (short)    = số người chơi; world+0x40 = mảng người chơi; world+0x7c (short) = người chơi hiện tại
//  player+0x109 (byte)   = dân tộc (1 Egyptian ... 16 Macedonian)
//  player+0x44 (char*)   = tên; player+0x50 (float*) = thuộc tính, [6] = đời hiện tại (1 Đá .. 4 Sắt)
//  player+0x84 (byte*)   = quan hệ với từng người chơi: 0 đồng minh, 1 trung lập, 3 kẻ địch
//  player+0x224          = bảng công nghệ: [+0] mảng 8 byte/công nghệ (word +4 = trạng thái, 3 = đã xong), [+4] word số lượng
//  world+4 (dword)       = thời gian trận (ms); game+0xa80 = loại bản đồ (0 Small Islands .. 8 Narrows)
#define ADDR_CUR_PANEL   (0x588138 + 0xc)
#define VT_GAME_SCREEN   0x54b7f0
#define ADDR_GAME        0x585e88

static int rd(uintptr_t addr, void *out, size_t n)
{
    SIZE_T got = 0;
    if (addr < 0x10000) return 0;
    return ReadProcessMemory(GetCurrentProcess(), (void *)addr, out, n, &got) && got == n;
}
static uint32_t rd32(uintptr_t a, int *ok) { uint32_t v = 0; if (!rd(a, &v, 4)) *ok = 0; return v; }

static int in_match(void)
{
#ifdef TIPS_TEST
    return 1;
#endif
    int ok = 1;
    uint32_t panel = rd32(ADDR_CUR_PANEL, &ok);
    if (!ok || !panel) return 0;
    uint32_t vt = rd32(panel, &ok);
    if (ok && vt == VT_GAME_SCREEN) return 1;
    uint32_t name = rd32(panel + 0x1c, &ok);
    char buf[16] = {0};
    if (ok && name && rd(name, buf, 12)) return !memcmp(buf, "Game Screen", 12);
    return 0;
}

static int my_civ(void) // 0 nếu KHÔNG đọc được
{
#ifdef TIPS_TEST
    return 4;
#endif
    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok);
    uint32_t world = ok && game ? rd32(game + 0x3f4, &ok) : 0;
    if (!ok || !world) return 0;
    int16_t cnt = 0, cur = 0;
    if (!rd(world + 0x3c, &cnt, 2) || !rd(world + 0x7c, &cur, 2)) return 0;
    if (cur < 0 || cur >= cnt || cnt > 9) return 0;
    uint32_t players = rd32(world + 0x40, &ok);
    uint32_t pl = ok && players ? rd32(players + cur * 4, &ok) : 0;
    uint8_t civ = 0;
    if (!ok || !pl || !rd(pl + 0x109, &civ, 1)) return 0;
    return (civ >= 1 && civ <= 16) ? civ : 0;
}

// --- trạng thái trận (đọc mỗi lần dựng lại chữ) ---
static uint32_t my_player(void)
{
    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok);
    uint32_t world = ok && game ? rd32(game + 0x3f4, &ok) : 0;
    if (!ok || !world) return 0;
    int16_t cnt = 0, cur = 0;
    if (!rd(world + 0x3c, &cnt, 2) || !rd(world + 0x7c, &cur, 2) || cur < 0 || cur >= cnt || cnt > 9) return 0;
    uint32_t players = rd32(world + 0x40, &ok);
    return ok && players ? rd32(players + cur * 4, &ok) : 0;
}
static int cur_age(void) // 1..4, 0 nếu KHÔNG đọc được
{
#ifdef TIPS_TEST
    return 3;
#endif
    int ok = 1; uint32_t pl = my_player(), attr = pl ? rd32(pl + 0x50, &ok) : 0;
    float f = 0;
    if (!ok || !attr || !rd(attr + 0x18, &f, 4)) return 0;
    int a = (int)(f + 0.5f);
    return a >= 1 && a <= 4 ? a : 0;
}
static int map_type(void) // 0..8, -1 nếu KHÔNG rõ
{
#ifdef TIPS_TEST
    return 1;
#endif
    int ok = 1; uint32_t game = rd32(ADDR_GAME, &ok), m = ok && game ? rd32(game + 0xa80, &ok) : 0xffffffff;
    return ok && m <= 8 ? (int)m : -1;
}
static int is_water_map(int m) { return m == 0 || m == 1 || m == 2 || m == 6 || m == 8; } // đảo, ven biển, Địa Trung Hải, eo biển
static int tech_done(int id)
{
#ifdef TIPS_TEST
    return id == 32 || id == 28; // giả lập: Chặt gỗ 2, Bánh xe đã xong
#endif
    int ok = 1; uint32_t pl = my_player(), tt = pl ? rd32(pl + 0x224, &ok) : 0, arr = tt ? rd32(tt, &ok) : 0;
    int16_t cnt = 0, st = 0;
    if (!ok || !arr || !rd(tt + 4, &cnt, 2) || id < 0 || id >= cnt) return 0;
    return rd(arr + id * 8 + 4, &st, 2) && st == 3;
}
typedef struct { int civ; wchar_t name[40]; } Enemy;
static int enemies(Enemy *out, int max)
{
#ifdef TIPS_TEST
    if (max < 2) return 0;
    out[0].civ = 9; wcscpy(out[0].name, L"Player 2"); out[1].civ = 2; wcscpy(out[1].name, L"Player 3");
    return 2;
#endif
    int ok = 1, n = 0;
    uint32_t game = rd32(ADDR_GAME, &ok), world = ok && game ? rd32(game + 0x3f4, &ok) : 0;
    if (!ok || !world) return 0;
    int16_t cnt = 0, cur = 0;
    if (!rd(world + 0x3c, &cnt, 2) || !rd(world + 0x7c, &cur, 2) || cur < 0 || cur >= cnt || cnt > 9) return 0;
    uint32_t players = rd32(world + 0x40, &ok), me = ok && players ? rd32(players + cur * 4, &ok) : 0;
    uint32_t dip = me ? rd32(me + 0x84, &ok) : 0;
    if (!ok || !dip) return 0;
    for (int i = 1; i < cnt && n < max; i++) { // 0 = Gaia
        uint8_t stance = 0, civ = 0;
        if (i == cur || !rd(dip + i, &stance, 1) || stance != 3) continue;
        uint32_t p = rd32(players + i * 4, &ok);
        if (!p || !rd(p + 0x109, &civ, 1)) continue;
        out[n].civ = civ; out[n].name[0] = 0;
        char nm[40] = {0}; uint32_t np = rd32(p + 0x44, &ok);
        if (np && rd(np, nm, 39)) { nm[39] = 0; MultiByteToWideChar(CP_ACP, 0, nm, -1, out[n].name, 40); }
        if (!out[n].name[0]) swprintf(out[n].name, 40, L"P%d", i + 1);
        n++;
    }
    return n;
}

/* ====================================================================== */
/*  4. Nội dung tips (aoe_tips.txt)                                        */
/* ====================================================================== */
//  "# CIV <id> Tên"  -> một dân tộc (id = mã dân tộc trong game, 1..16)
//  dòng thường ngay sau tiêu đề -> bonus / ghi chú chung
//  "## Tên mục"      -> mục con (vd: Đời Đồng, Đời Sắt); dòng "!" = tô xanh
#define MAXLINES 24
typedef struct { wchar_t *text[MAXLINES]; int n; } Block;
#define MAXSUB 8
typedef struct { int id; wchar_t *title; Block general; wchar_t *subName[MAXSUB]; Block sub[MAXSUB]; int nsub; } Page;

static Page g_civs[40];
static int g_ncivs;
static Page g_foes[40];            // aoe_tips_doithu.txt: cách đối phó từng dân tộc
static int g_nfoes;
static char g_loadErr[200];

static int g_corner = 1, g_font, g_visible = 1, g_autoF11 = 1, g_autoF4 = 1;
// --- tuỳ chỉnh (aoe_tips.ini; bộ cài có giao diện để sửa) ---
static wchar_t g_fontName[64] = L"Arial";
static int g_bold;                 // 1 = chữ đậm toàn bộ
static int g_outline = 1;          // viền đen quanh chữ
static int g_level = 1;            // 0 chi tiết · 1 trung bình · 2 tóm tắt
static int g_widthCh = 36;         // độ rộng khung (tính theo cỡ chữ)
static int g_marginX = 8, g_marginY = 0;
static int g_autoHideMin;          // tự ẩn sau N phút trong trận (0 = KHÔNG)
static int g_showTraits = 1, g_showUpg = 1;
static COLORREF g_cTitle = RGB(255, 220, 80), g_cTrait = RGB(120, 210, 255),
                g_cHead = RGB(255, 220, 80), g_cUnit = RGB(120, 255, 120), g_cText = RGB(255, 255, 255);
static volatile int g_hiddenThisMatch;  // đã tự ẩn trong trận này
static volatile DWORD g_levelFlash;      // hiện tên cấp độ ở dòng tiêu đề tới thời điểm này
// --- tính năng trong trận ---
static int g_onlyAge = 1;          // chỉ hiện mục của đời đang chơi (hoặc đời sắp tới)
static int g_enemyInfo = 1;        // hiện dân tộc đối thủ + cách đối phó
static int g_hideDone = 1;         // ẩn nâng cấp đã nghiên cứu
static int g_fixRClick = 1;        // click phải nhanh KHÔNG bị Windows nuốt thành double-click
static int g_blockF1 = 1;          // F1 KHÔNG mở bảng trợ giúp của game (khỏi bấm nhầm)
static int g_mapTips = 1;          // mục "Bản đồ nước": bật = hiện khi bản đồ có nhiều nước, tắt = KHÔNG hiện
static int g_lang;                 // 0 tiếng Việt, 1 English
static int g_d3kt = 1;             // 1 = hướng dẫn theo luật D3KT (Đời 3 Không Thành), 0 = luật tự do
static int g_stats = 1;            // ghi thống kê trận vào thư mục stats
static int g_statsOverlay = 1;     // trong trận: mốc của bạn + tổng kết cuối trận
static int g_keyHome = VK_F6, g_keyToggle = VK_F7, g_keyCiv = VK_F8, g_keyCorner = VK_F9;
static const wchar_t *LEVEL_NAME[2][3] = {{L"Chi tiết", L"Trung bình", L"Tóm tắt"}, {L"Detailed", L"Standard", L"Brief"}};
// [ngôn ngữ][0 luật D3KT, 1 luật tự do][mức]
static const wchar_t *LEVEL_FILE[2][2][3] = {
    {{L"aoe_tips_chitiet.txt", L"aoe_tips.txt", L"aoe_tips_tomtat.txt"},
     {L"aoe_tips_tudo_chitiet.txt", L"aoe_tips_tudo.txt", L"aoe_tips_tudo_tomtat.txt"}},
    {{L"aoe_tips_en_detailed.txt", L"aoe_tips_en.txt", L"aoe_tips_en_brief.txt"},
     {L"aoe_tips_en_open_detailed.txt", L"aoe_tips_en_open.txt", L"aoe_tips_en_open_brief.txt"}}};
static const wchar_t *FOE_FILE[2][2] = {{L"aoe_tips_doithu.txt", L"aoe_tips_tudo_doithu.txt"},
                                       {L"aoe_tips_en_enemy.txt", L"aoe_tips_en_open_enemy.txt"}};
#define TR(vi, en) (g_lang ? (en) : (vi))
static int g_manual;        // 0 = tự nhận dân tộc; >0 = id dân tộc đang xem thủ công
static int g_shownCiv;      // dân tộc đang vẽ
static volatile LONG g_dirty = 1;

static void blk_add(Block *b, const wchar_t *s) { if (b->n < MAXLINES) b->text[b->n++] = _wcsdup(s); }
static void blk_trim(Block *b)
{
    while (b->n && !b->text[b->n - 1][0]) free(b->text[--b->n]);
    while (b->n && !b->text[0][0]) { free(b->text[0]); memmove(b->text, b->text + 1, (--b->n) * sizeof(wchar_t *)); }
}
static void free_pageset(Page *arr, int *n)
{
    for (int i = 0; i < *n; i++) {
        Page *p = &arr[i];
        free(p->title);
        for (int k = 0; k < p->general.n; k++) free(p->general.text[k]);
        for (int j = 0; j < p->nsub; j++) { free(p->subName[j]); for (int k = 0; k < p->sub[j].n; k++) free(p->sub[j].text[k]); }
    }
    memset(arr, 0, sizeof(Page) * 40);
    *n = 0;
}
static Page *find_in(Page *arr, int n, int id)
{
    for (int i = 0; i < n; i++) if (arr[i].id == id) return &arr[i];
    return NULL;
}
static Page *find_civ(int id) { return find_in(g_civs, g_ncivs, id); }

// đọc 1 file tips vào arr; trả về 0 nếu KHÔNG mở được
static int load_pageset(const wchar_t *name, Page *arr, int *n)
{
    free_pageset(arr, n);
    wchar_t path[MAX_PATH];
    swprintf(path, MAX_PATH, L"%ls\\%ls", g_gameDir, name);
    FILE *f = _wfopen(path, L"rb");
    if (!f) return 0;
    char line[2048]; wchar_t w[2048];
    Page *cur = NULL; Block *target = NULL;
    while (fgets(line, sizeof line, f)) {
        char *s = line;
        if ((unsigned char)s[0] == 0xEF && (unsigned char)s[1] == 0xBB && (unsigned char)s[2] == 0xBF) s += 3;
        size_t L = strlen(s);
        while (L && (s[L - 1] == '\n' || s[L - 1] == '\r' || s[L - 1] == ' ' || s[L - 1] == '\t')) s[--L] = 0;
        if (s[0] == '/' && s[1] == '/') continue;
        MultiByteToWideChar(CP_UTF8, 0, s, -1, w, 2048);
        if (!wcsncmp(w, L"# CIV ", 6)) {
            if (*n >= 40) { cur = NULL; target = NULL; continue; }
            cur = &arr[(*n)++];
            wchar_t *t = w + 6, *end;
            long id = wcstol(t, &end, 10);
            if (end != t) { cur->id = (int)id; t = end; while (*t == L' ') t++; }
            else cur->id = *n;
            cur->title = _wcsdup(t);
            target = &cur->general;
        } else if (!wcsncmp(w, L"# ", 2)) {
            cur = NULL; target = NULL;
        } else if (!wcsncmp(w, L"## ", 3) && cur) {
            if (cur->nsub < MAXSUB) { cur->subName[cur->nsub] = _wcsdup(w + 3); target = &cur->sub[cur->nsub++]; }
            else target = NULL;
        } else if (target) blk_add(target, w);
    }
    fclose(f);
    for (int i = 0; i < *n; i++) { blk_trim(&arr[i].general); for (int j = 0; j < arr[i].nsub; j++) blk_trim(&arr[i].sub[j]); }
    return 1;
}

static void load_tips(void)
{
    g_loadErr[0] = 0;
    int lv = g_level < 0 || g_level > 2 ? 1 : g_level, lg = g_lang ? 1 : 0, ru = g_d3kt ? 0 : 1;
    if (!load_pageset(LEVEL_FILE[lg][ru][lv], g_civs, &g_ncivs) &&  // thiếu file mức này
        !load_pageset(LEVEL_FILE[lg][ru][1], g_civs, &g_ncivs) &&   // -> bản trung bình cùng ngôn ngữ, cùng luật
        !load_pageset(LEVEL_FILE[lg][0][1], g_civs, &g_ncivs) &&    // -> bản trung bình luật D3KT
        !load_pageset(L"aoe_tips.txt", g_civs, &g_ncivs))           // -> bản tiếng Việt
        strcpy(g_loadErr, "Khong tim thay aoe_tips.txt trong thu muc game");
    if (!load_pageset(FOE_FILE[lg][ru], g_foes, &g_nfoes) && !load_pageset(FOE_FILE[lg][0], g_foes, &g_nfoes))
        load_pageset(FOE_FILE[0][0], g_foes, &g_nfoes);
}

static COLORREF parse_color(const char *v, COLORREF def)
{
    while (*v == ' ' || *v == '#') v++;
    char *end; unsigned long x = strtoul(v, &end, 16);
    if (end == v) return def;
    return RGB((x >> 16) & 0xFF, (x >> 8) & 0xFF, x & 0xFF);
}
static void put_color(FILE *f, const char *k, COLORREF c)
{
    fprintf(f, "%s=%02X%02X%02X\n", k, GetRValue(c), GetGValue(c), GetBValue(c));
}
static int clampi(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
// "F7" -> VK_F7 (chỉ nhận F1..F12)
static int parse_key(const char *v, int def)
{
    while (*v == ' ') v++;
    if ((v[0] == 'F' || v[0] == 'f') && v[1]) { int k = atoi(v + 1); if (k >= 1 && k <= 12) return VK_F1 + k - 1; }
    return def;
}
static const wchar_t *key_name(int vk)
{
    static wchar_t b[4][8]; static int i;
    i = (i + 1) & 3;
    if (vk >= VK_F1 && vk <= VK_F12) swprintf(b[i], 8, L"F%d", vk - VK_F1 + 1); else wcscpy(b[i], L"?");
    return b[i];
}

static void cfg_path(wchar_t *p) { swprintf(p, MAX_PATH, L"%ls\\aoe_tips.ini", g_gameDir); }

static void load_cfg(void)
{
    wchar_t p[MAX_PATH];
    cfg_path(p);
    FILE *f = _wfopen(p, L"rb");
    if (!f) return;
    char line[256];
    while (fgets(line, sizeof line, f)) {
        char *s = line;
        if ((unsigned char)s[0] == 0xEF && (unsigned char)s[1] == 0xBB && (unsigned char)s[2] == 0xBF) s += 3;
        char *eq = strchr(s, '=');
        if (!eq || s[0] == ';' || s[0] == '#') continue;
        *eq = 0;
        char *k = s, *v = eq + 1;
        size_t L = strlen(v);
        while (L && (v[L - 1] == '\n' || v[L - 1] == '\r' || v[L - 1] == ' ')) v[--L] = 0;
        while (*k == ' ') k++;
        L = strlen(k); while (L && k[L - 1] == ' ') k[--L] = 0;
        int n = atoi(v);
        if (!strcmp(k, "corner")) g_corner = n & 3;
        else if (!strcmp(k, "font")) g_font = clampi(n, 0, 40);
        else if (!strcmp(k, "visible")) g_visible = n != 0;
        else if (!strcmp(k, "auto_f11")) g_autoF11 = n != 0;
        else if (!strcmp(k, "auto_f4")) g_autoF4 = n != 0;
        else if (!strcmp(k, "font_name")) { if (*v) MultiByteToWideChar(CP_UTF8, 0, v, -1, g_fontName, 63); }
        else if (!strcmp(k, "bold")) g_bold = n != 0;
        else if (!strcmp(k, "outline")) g_outline = n != 0;
        else if (!strcmp(k, "level")) g_level = clampi(n, 0, 2);
        else if (!strcmp(k, "width")) g_widthCh = clampi(n, 20, 60);
        else if (!strcmp(k, "margin_x")) g_marginX = clampi(n, 0, 400);
        else if (!strcmp(k, "margin_y")) g_marginY = clampi(n, 0, 400);
        else if (!strcmp(k, "auto_hide_min")) g_autoHideMin = clampi(n, 0, 120);
        else if (!strcmp(k, "show_traits")) g_showTraits = n != 0;
        else if (!strcmp(k, "show_upgrades")) g_showUpg = n != 0;
        else if (!strcmp(k, "color_title")) g_cTitle = parse_color(v, g_cTitle);
        else if (!strcmp(k, "color_trait")) g_cTrait = parse_color(v, g_cTrait);
        else if (!strcmp(k, "color_head")) g_cHead = parse_color(v, g_cHead);
        else if (!strcmp(k, "color_unit")) g_cUnit = parse_color(v, g_cUnit);
        else if (!strcmp(k, "color_text")) g_cText = parse_color(v, g_cText);
        else if (!strcmp(k, "only_current_age")) g_onlyAge = n != 0;
        else if (!strcmp(k, "enemy_info")) g_enemyInfo = n != 0;
        else if (!strcmp(k, "hide_done_upgrades")) g_hideDone = n != 0;
        else if (!strcmp(k, "map_tips")) g_mapTips = n != 0;
        else if (!strcmp(k, "fix_rclick")) g_fixRClick = n != 0;
        else if (!strcmp(k, "block_f1")) g_blockF1 = n != 0;
        else if (!strcmp(k, "lang")) g_lang = !_stricmp(v, "en");
        else if (!strcmp(k, "d3kt")) g_d3kt = n != 0;
        else if (!strcmp(k, "stats")) g_stats = n != 0;
        else if (!strcmp(k, "stats_overlay")) g_statsOverlay = n != 0;
        else if (!strcmp(k, "key_home")) g_keyHome = parse_key(v, g_keyHome);
        else if (!strcmp(k, "key_toggle")) g_keyToggle = parse_key(v, g_keyToggle);
        else if (!strcmp(k, "key_civ")) g_keyCiv = parse_key(v, g_keyCiv);
        else if (!strcmp(k, "key_corner")) g_keyCorner = parse_key(v, g_keyCorner);
    }
    fclose(f);
}
static void save_cfg(void)
{
    wchar_t p[MAX_PATH];
    cfg_path(p);
    FILE *f = _wfopen(p, L"wb");
    if (!f) return;
    char fn[200]; WideCharToMultiByte(CP_UTF8, 0, g_fontName, -1, fn, sizeof fn, NULL, NULL);
    fprintf(f, "corner=%d\r\nfont=%d\r\nfont_name=%s\r\nbold=%d\r\noutline=%d\r\nlevel=%d\r\nvisible=%d\r\n"
               "width=%d\r\nmargin_x=%d\r\nmargin_y=%d\r\nauto_hide_min=%d\r\nshow_traits=%d\r\nshow_upgrades=%d\r\n"
               "auto_f4=%d\r\nauto_f11=%d\r\n",
            g_corner, g_font, fn, g_bold, g_outline, g_level, g_visible, g_widthCh, g_marginX, g_marginY,
            g_autoHideMin, g_showTraits, g_showUpg, g_autoF4, g_autoF11);
    fclose(f);
    // màu ghi theo dạng RRGGBB
    f = _wfopen(p, L"ab");
    if (!f) return;
    put_color(f, "color_title", g_cTitle); put_color(f, "color_trait", g_cTrait); put_color(f, "color_head", g_cHead);
    put_color(f, "color_unit", g_cUnit); put_color(f, "color_text", g_cText);
    fprintf(f, "only_current_age=%d\r\nenemy_info=%d\r\nhide_done_upgrades=%d\r\n"
               "map_tips=%d\r\nlang=%s\r\nkey_home=F%d\r\nkey_toggle=F%d\r\nkey_civ=F%d\r\nkey_corner=F%d\r\nfix_rclick=%d\r\nblock_f1=%d\r\nd3kt=%d\r\n"
               "stats=%d\r\nstats_overlay=%d\r\n",
            g_onlyAge, g_enemyInfo, g_hideDone, g_mapTips, g_lang ? "en" : "vi",
            g_keyHome - VK_F1 + 1, g_keyToggle - VK_F1 + 1, g_keyCiv - VK_F1 + 1, g_keyCorner - VK_F1 + 1, g_fixRClick, g_blockF1, g_d3kt,
            g_stats, g_statsOverlay);
    fclose(f);
}

// Thời điểm sửa file, để tự nạp lại khi bộ cài / Notepad thay đổi
static ULONGLONG file_stamp(const wchar_t *name)
{
    wchar_t p[MAX_PATH]; WIN32_FILE_ATTRIBUTE_DATA a;
    swprintf(p, MAX_PATH, L"%ls\\%ls", g_gameDir, name);
    if (!GetFileAttributesExW(p, GetFileExInfoStandard, &a)) return 0;
    return ((ULONGLONG)a.ftLastWriteTime.dwHighDateTime << 32) | (a.ftLastWriteTime.dwLowDateTime ^ a.nFileSizeLow);
}

/* ====================================================================== */
/*  4b. Thống kê trận: ghi số liệu ra <thư mục game>\stats\*.txt           */
/* ====================================================================== */
//  Chỉ ĐỌC bộ nhớ game, mỗi 2 giây (giờ trong game) lấy 1 mẫu; ghi file mỗi phút và lúc rời trận.
//  world+4 = giờ trận (ms, dừng khi tạm dừng); player+0x80 = kết quả (0 đang chơi, 1 thắng -> viccheck.slp, khác = thua)
//  Thuộc tính người chơi (float): 0 thực, 1 gỗ, 2 đá, 3 vàng, 4 chỗ trống nhà, 6 đời, 11 dân, 19 tổng quân,
//  20 giết được, 21 số công nghệ, 22 % bản đồ đã khám phá, 32 giới hạn dân. Mẫu [raw] ghi đủ 48 ô để đối chiếu.
#define ST_STEP   2       // giây giữa 2 mẫu
#define ST_MAXS   4000    // ~2 giờ 13 phút
#define ST_NATTR  48
#define ST_MAXEV  800
#define ST_MAXRAW 300
#define ST_MAXTECH 256
static const int ST_COLS[] = {0, 1, 2, 3, 4, 6, 11, 19, 20, 21, 22};
#define ST_NCOL (int)(sizeof ST_COLS / sizeof ST_COLS[0])
typedef struct {
    int active, finished, outFlushed;
    uint32_t world;
    int lastT, lastRawT, lastFlushT;
    SYSTEMTIME start;
    int civ, map, d3kt, players, result;
    char name[64];
    Enemy en[8]; int nen;
    int ageAt[5];                                   // giây lên xong đời 2..4 (-1 = chưa)
    int prevAge;
    int avg[5];                                     // trung bình lên đời của 10 trận trước cùng luật (-1 = chưa đủ)
    int housedFrom, housedTotal, housedCount, maxPop;
    int16_t techSt[ST_MAXTECH]; int ntech;          // trạng thái công nghệ lần trước
    int nev; struct { int t, id, st; } ev[ST_MAXEV]; // công nghệ đổi trạng thái
    int ns; struct { int t; float v[ST_NCOL]; } s[ST_MAXS];
    int nraw; struct { int t; float v[ST_NATTR]; } raw[ST_MAXRAW];
    wchar_t path[MAX_PATH];
} StatRec;
static StatRec g_rec;

static int game_ms(uint32_t *world_out)
{
    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok), world = ok && game ? rd32(game + 0x3f4, &ok) : 0;
    uint32_t ms = world ? rd32(world + 4, &ok) : 0;
    if (world_out) *world_out = world;
    return ok && world ? (int)ms : -1;
}
static int read_attrs(float *v, int n)
{
    int ok = 1; uint32_t pl = my_player(), attr = pl ? rd32(pl + 0x50, &ok) : 0;
    memset(v, 0, n * sizeof *v);
    return ok && attr && rd(attr, v, n * sizeof *v);
}
static int my_result(void) // 0 đang chơi, 1 thắng, 2 thua, -1 KHÔNG đọc được
{
    uint8_t b = 0; uint32_t pl = my_player();
    if (!pl || !rd(pl + 0x80, &b, 1)) return -1;
    return b == 0 ? 0 : b == 1 ? 1 : 2;
}
static void put_utf8(FILE *f, const wchar_t *w)
{
    char b[256]; WideCharToMultiByte(CP_UTF8, 0, w, -1, b, sizeof b, NULL, NULL); fputs(b, f);
}

static void rec_flush(int inMatch)
{
    StatRec *r = &g_rec;
    if (!r->active || r->lastT < 60) return; // trận dưới 1 phút: bỏ
    wchar_t dir[MAX_PATH], tmp[MAX_PATH];
    swprintf(dir, MAX_PATH, L"%ls\\stats", g_gameDir);
    CreateDirectoryW(dir, NULL);
    if (!r->path[0])
        swprintf(r->path, MAX_PATH, L"%ls\\%04d%02d%02d_%02d%02d%02d.txt", dir, r->start.wYear, r->start.wMonth,
                 r->start.wDay, r->start.wHour, r->start.wMinute, r->start.wSecond);
    swprintf(tmp, MAX_PATH, L"%ls.tmp", r->path);
    FILE *f = _wfopen(tmp, L"wb");
    if (!f) return;
    static const char *RES[] = {"playing", "won", "lost"};
    const char *res = r->finished ? (r->result == 1 ? "won" : r->result == 2 ? "lost" : "unknown")
                                  : inMatch ? RES[r->result >= 0 && r->result <= 2 ? r->result : 0] : "unknown";
    fprintf(f, "; AoE Tips - thong ke tran (UTF-8)\r\nversion=1\r\n");
    fprintf(f, "start=%04d-%02d-%02d %02d:%02d:%02d\r\n", r->start.wYear, r->start.wMonth, r->start.wDay,
            r->start.wHour, r->start.wMinute, r->start.wSecond);
    fprintf(f, "civ=%d\r\nplayer=%s\r\nmap=%d\r\nd3kt=%d\r\nplayers=%d\r\nresult=%s\r\nduration=%d\r\n",
            r->civ, r->name, r->map, r->d3kt, r->players, res, r->lastT);
    for (int a = 2; a <= 4; a++) fprintf(f, "age%d=%d\r\n", a, r->ageAt[a]);
    for (int i = 0; i < r->nen; i++) { fprintf(f, "enemy=%d,", r->en[i].civ); put_utf8(f, r->en[i].name); fputs("\r\n", f); }
    fputs("[tech]\r\nt,id,state\r\n", f);
    for (int i = 0; i < r->nev; i++) fprintf(f, "%d,%d,%d\r\n", r->ev[i].t, r->ev[i].id, r->ev[i].st);
    fputs("[samples]\r\nt", f);
    for (int c = 0; c < ST_NCOL; c++) fprintf(f, ",a%d", ST_COLS[c]);
    fputs("\r\n", f);
    for (int i = 0; i < r->ns; i++) {
        fprintf(f, "%d", r->s[i].t);
        for (int c = 0; c < ST_NCOL; c++) fprintf(f, ",%g", r->s[i].v[c]);
        fputs("\r\n", f);
    }
    fputs("[raw]\r\n", f);
    for (int i = 0; i < r->nraw; i++) {
        fprintf(f, "%d", r->raw[i].t);
        for (int c = 0; c < ST_NATTR; c++) fprintf(f, ",%g", r->raw[i].v[c]);
        fputs("\r\n", f);
    }
    fclose(f);
    MoveFileExW(tmp, r->path, MOVEFILE_REPLACE_EXISTING);
}

// trung bình mốc lên đời từ các file trận đã ghi (10 trận gần nhất cùng luật, cần ít nhất 3 trận có mốc đó)
static int cmp_wstr(const void *a, const void *b) { return wcscmp((const wchar_t *)a, (const wchar_t *)b); }
static void load_avgs(int d3kt, int *avg)
{
    static wchar_t names[600][32];
    int nn = 0;
    wchar_t pat[MAX_PATH]; WIN32_FIND_DATAW fd;
    for (int a = 0; a < 5; a++) avg[a] = -1;
    swprintf(pat, MAX_PATH, L"%ls\\stats\\*.txt", g_gameDir);
    HANDLE h = FindFirstFileW(pat, &fd);
    if (h == INVALID_HANDLE_VALUE) return;
    do { if (nn < 600 && wcslen(fd.cFileName) < 32) wcscpy(names[nn++], fd.cFileName); } while (FindNextFileW(h, &fd));
    FindClose(h);
    qsort(names, nn, sizeof names[0], cmp_wstr);
    int sum[5] = {0}, cnt[5] = {0}, used = 0;
    for (int i = nn - 1; i >= 0 && used < 10; i--) {
        wchar_t fp[MAX_PATH]; swprintf(fp, MAX_PATH, L"%ls\\stats\\%ls", g_gameDir, names[i]);
        FILE *f = _wfopen(fp, L"rb");
        if (!f) continue;
        char line[128]; int d = 1, ag[5] = {-1, -1, -1, -1, -1};
        while (fgets(line, sizeof line, f) && line[0] != '[') {
            if (!strncmp(line, "d3kt=", 5)) d = atoi(line + 5);
            else if (!strncmp(line, "age", 3) && line[3] >= '2' && line[3] <= '4' && line[4] == '=') ag[line[3] - '0'] = atoi(line + 5);
        }
        fclose(f);
        if ((d != 0) != (d3kt != 0)) continue;
        used++;
        for (int a = 2; a <= 4; a++) if (ag[a] > 0) { sum[a] += ag[a]; cnt[a]++; }
    }
    for (int a = 2; a <= 4; a++) if (cnt[a] >= 3) avg[a] = sum[a] / cnt[a];
}

static void rec_begin(uint32_t world, int t)
{
    StatRec *r = &g_rec;
    memset(r, 0, sizeof *r);
    r->active = 1; r->world = world; r->lastT = t; r->lastRawT = -1000; r->lastFlushT = t;
    GetLocalTime(&r->start);
    if (t > 5) { // vào giữa trận (nạp game đã lưu): lùi giờ bắt đầu cho khớp
        FILETIME ft; SystemTimeToFileTime(&r->start, &ft);
        ULARGE_INTEGER u = {{ft.dwLowDateTime, ft.dwHighDateTime}}; u.QuadPart -= (ULONGLONG)t * 10000000ull;
        ft.dwLowDateTime = u.LowPart; ft.dwHighDateTime = u.HighPart; FileTimeToSystemTime(&ft, &r->start);
    }
    r->civ = my_civ(); r->map = map_type(); r->d3kt = g_d3kt;
    r->ageAt[2] = r->ageAt[3] = r->ageAt[4] = -1;
    r->prevAge = cur_age();
    r->housedFrom = -1;
    load_avgs(r->d3kt, r->avg);
    int ok = 1; uint32_t pl = my_player(), np = pl ? rd32(pl + 0x44, &ok) : 0;
    if (np && rd(np, r->name, 63)) {
        r->name[63] = 0; wchar_t w[64]; MultiByteToWideChar(CP_ACP, 0, r->name, -1, w, 64);
        WideCharToMultiByte(CP_UTF8, 0, w, -1, r->name, sizeof r->name, NULL, NULL);
        for (char *c = r->name; *c; c++) if (*c == '\r' || *c == '\n') *c = ' ';
    }
    int16_t cnt = 0; uint32_t game = rd32(ADDR_GAME, &ok);
    if (game && rd(world + 0x3c, &cnt, 2)) r->players = cnt - 1; // trừ Gaia
    r->nen = enemies(r->en, 8);
    // trạng thái công nghệ ban đầu (KHÔNG ghi sự kiện)
    uint32_t tt = pl ? rd32(pl + 0x224, &ok) : 0, arr = tt ? rd32(tt, &ok) : 0;
    int16_t n = 0;
    if (arr && rd(tt + 4, &n, 2) && n > 0) {
        r->ntech = n > ST_MAXTECH ? ST_MAXTECH : n;
        for (int i = 0; i < r->ntech; i++) { r->techSt[i] = -1; rd(arr + i * 8 + 4, &r->techSt[i], 2); }
    }
    logf_("thong ke: tran moi t=%d civ=%d map=%d players=%d enemies=%d", t, r->civ, r->map, r->players, r->nen);
}

static void rec_sample(int t)
{
    StatRec *r = &g_rec;
    float a[ST_NATTR];
    if (!read_attrs(a, ST_NATTR)) return;
    if (r->ns < ST_MAXS) {
        r->s[r->ns].t = t;
        for (int c = 0; c < ST_NCOL; c++) r->s[r->ns].v[c] = a[ST_COLS[c]];
        r->ns++;
    }
    if (t - r->lastRawT >= 30 && r->nraw < ST_MAXRAW) {
        r->lastRawT = t; r->raw[r->nraw].t = t; memcpy(r->raw[r->nraw].v, a, sizeof a); r->nraw++;
    }
    int age = (int)(a[6] + 0.5f);
    if (age >= 2 && age <= 4 && age > r->prevAge) {
        for (int k = r->prevAge + 1; k <= age; k++) if (k >= 2 && r->ageAt[k] < 0) r->ageAt[k] = t;
        logf_("thong ke: len doi %d luc %d:%02d", age, t / 60, t % 60);
    }
    if (age >= 1 && age <= 4) r->prevAge = age;
    // bị chặn nhà: hết chỗ trống nhưng chưa đạt giới hạn dân của trận (ô 32)
    int housed = a[4] <= 0 && a[11] > 0 && a[11] < (a[32] > 0 ? a[32] : 200);
    if (housed && r->housedFrom < 0) { r->housedFrom = t; r->housedCount++; }
    if (!housed && r->housedFrom >= 0) { r->housedTotal += t - r->housedFrom; r->housedFrom = -1; }
    if ((int)a[11] > r->maxPop) r->maxPop = (int)a[11];
    // công nghệ đổi trạng thái (bấm nghiên cứu / xong)
    int ok = 1; uint32_t pl = my_player(), tt = pl ? rd32(pl + 0x224, &ok) : 0, arr = tt ? rd32(tt, &ok) : 0;
    for (int i = 0; arr && i < r->ntech; i++) {
        int16_t st = -1;
        if (!rd(arr + i * 8 + 4, &st, 2) || st == r->techSt[i]) continue;
        r->techSt[i] = st;
        if (r->nev < ST_MAXEV) { r->ev[r->nev].t = t; r->ev[r->nev].id = i; r->ev[r->nev].st = st; r->nev++; }
    }
    int res = my_result();
    if (res >= 0) r->result = res;
    if (r->nen == 0) r->nen = enemies(r->en, 8); // quan hệ ngoại giao có thể đặt sau vài giây
}

// Gọi liên tục từ key_thread. im = đang ở màn hình trận.
static void rec_tick(int im)
{
    if (!g_stats) { g_rec.active = 0; return; }
    StatRec *r = &g_rec;
    if (!im) {
        if (r->active && !r->outFlushed) { // rời màn hình trận (tổng kết, menu, thoát): ghi 1 lần
            r->outFlushed = 1;
            int res = my_result();
            if (res > 0) { r->result = res; r->finished = 1; }
            rec_flush(0);
            logf_("thong ke: roi tran t=%d ket qua=%d, %d mau", r->lastT, r->result, r->ns);
        }
        return;
    }
    uint32_t world = 0; int ms = game_ms(&world);
    if (ms < 0 || !world) return;
    int t = ms / 1000;
    if (!r->active || world != r->world || t < r->lastT - 10) { // trận mới (hoặc world dùng lại địa chỉ cũ)
        if (r->active && !r->outFlushed) rec_flush(0);
        rec_begin(world, t);
        rec_sample(t);
        return;
    }
    r->outFlushed = 0;
    if (r->finished) { // quay lại trận sau khi xem tổng kết: ghi tiếp
        int res = my_result();
        if (res == 0) r->finished = 0;
    }
    if (t >= r->lastT + ST_STEP) {
        r->lastT = t;
        rec_sample(t);
        if (r->result > 0 && !r->finished) { r->finished = 1; g_hiddenThisMatch = 0; rec_flush(1); logf_("thong ke: ket qua=%d luc %d", r->result, t); }
        if (t - r->lastFlushT >= 60) { r->lastFlushT = t; rec_flush(1); }
    }
}

/* ====================================================================== */
/*  5. Dựng ảnh overlay (RGB + mask) bằng GDI vào DIB 32-bit               */
/* ====================================================================== */
#define C_GOLD  RGB(255, 220, 80)
#define C_WHITE RGB(255, 255, 255)
#define C_CYAN  RGB(120, 210, 255)
#define C_GREEN RGB(120, 255, 120)
#define C_GREY  RGB(190, 190, 190)
#define C_RED   RGB(255, 90, 60)
#define C_BLACK RGB(0, 0, 0)

typedef struct { const wchar_t *t; COLORREF c; int bold; } OLine;

static uint32_t *g_img;            // 0 = trong suốt, 0x01RRGGBB = chữ, 0x02000000 = nền tối
static int g_iw, g_ih, g_ix, g_iy;
static int g_builtFor_w, g_builtFor_h;

// tên nâng cấp (như trong file tips) -> mã công nghệ trong game; dùng để ẩn nâng cấp đã nghiên cứu
static const struct { const wchar_t *name; int id; } UPG[] = {
    {L"Chặt gỗ 1", 107}, {L"Chặt gỗ 2", 32}, {L"Chặt gỗ 3", 110}, {L"Bánh xe", 28},
    {L"Đầu máu", 34}, {L"Lên lửa", 37}, {L"Hậu cần", 121}, {L"Quý tộc", 113}, {L"Kỹ thuật", 35},
    {L"Công 1", 46}, {L"Công 2", 51}, {L"Công 3", 52},
    {L"Áo cung 2", 44}, {L"Áo cung 3", 49}, {L"Áo ngựa 2", 45}, {L"Áo ngựa 3", 50},
    {L"Chiêng đồng", 47}, {L"Chiêng sắt", 117},
    {L"Huyền bí", 21}, {L"Thiên văn", 22}, {L"Độc thần", 19}, {L"Hậu thế", 18}, {L"Cuồng tín", 20},
    {L"Tên lửa", 37}, {L"Vòng ngọc", 113}, {L"Bánh răng", 35}, {L"Logistic", 121}, {L"Bắn chặn", 106},
    // English
    {L"Woodworking", 107}, {L"Artisanship", 32}, {L"Craftsmanship", 110}, {L"Wheel", 28},
    {L"Nobility", 34}, {L"Alchemy", 37}, {L"Logistics", 121}, {L"Aristocracy", 113}, {L"Engineering", 35},
    {L"Toolworking", 46}, {L"Metalworking", 51}, {L"Metallurgy", 52},
    {L"Archer Scale Armor", 44}, {L"Archer Chain Mail", 49}, {L"Cavalry Scale Armor", 45}, {L"Cavalry Chain Mail", 50},
    {L"Bronze Shield", 47}, {L"Iron Shield", 117},
    {L"Mysticism", 21}, {L"Astrology", 22}, {L"Monotheism", 19}, {L"Afterlife", 18}, {L"Fanaticism", 20}, {L"Ballistics", 106},
};
static int upg_id(const wchar_t *item)
{
    while (*item == L' ') item++;
    for (size_t i = 0; i < sizeof UPG / sizeof UPG[0]; i++) {
        size_t n = wcslen(UPG[i].name);
        if (!wcsncmp(item, UPG[i].name, n) && (item[n] == 0 || item[n] == L' ' || item[n] == L'(')) return UPG[i].id;
    }
    return -1;
}
static int is_upgrade_line(const wchar_t *t) { return !wcsncmp(t, L"Nâng cấp", 8) || !wcsncmp(t, L"Upgrades", 8); }

// bỏ các nâng cấp đã nghiên cứu khỏi dòng "Nâng cấp: A, B (BM) · C (BC)". Trả về 0 nếu đã xong hết.
static int strip_done(const wchar_t *src, wchar_t *out, int outn)
{
    const wchar_t *colon = wcschr(src, L':');
    if (!colon) { wcsncpy(out, src, outn - 1); out[outn - 1] = 0; return 1; }
    int prefix = (int)(colon - src) + 1, kept = 0;
    wchar_t body[1024]; wcsncpy(body, colon + 1, 1023); body[1023] = 0;
    wcsncpy(out, src, prefix); out[prefix] = 0;
    wchar_t *grp = body;
    while (grp && *grp) {
        wchar_t *next = wcsstr(grp, L" · ");
        if (next) { *next = 0; next += 3; }
        // tách hậu tố nhà "(BM)" ở cuối nhóm
        wchar_t *suf = wcsrchr(grp, L'(');
        wchar_t sufbuf[64] = L"";
        if (suf && suf > grp && wcschr(suf, L')') && wcschr(suf, L')')[1] == 0) {
            // chỉ coi là tên nhà nếu đứng sau một nhóm tên khác (vd "... (máu phù) (BP)")
            wcsncpy(sufbuf, suf, 63); *suf = 0;
        }
        wchar_t items[512] = L""; int nitems = 0;
        wchar_t *it = grp;
        while (it && *it) {
            wchar_t *nx = wcsstr(it, L", ");
            if (nx) { *nx = 0; nx += 2; }
            wchar_t tmp[200]; wcsncpy(tmp, it, 199); tmp[199] = 0;
            size_t L = wcslen(tmp); while (L && tmp[L - 1] == L' ') tmp[--L] = 0;
            wchar_t *t = tmp; while (*t == L' ') t++;
            int id = upg_id(t);
            if (*t && !(id >= 0 && tech_done(id))) {
                if (nitems++) wcsncat(items, L", ", 511 - wcslen(items));
                wcsncat(items, t, 511 - wcslen(items));
            }
            it = nx;
        }
        if (nitems) {
            wcsncat(out, kept++ ? L" · " : L" ", outn - 1 - wcslen(out));
            wcsncat(out, items, outn - 1 - wcslen(out));
            if (sufbuf[0]) { wcsncat(out, L" ", outn - 1 - wcslen(out)); wcsncat(out, sufbuf, outn - 1 - wcslen(out)); }
        }
        grp = next;
    }
    return kept > 0;
}

// số đời trong tên mục: "Đời 3:" / "Age 3:" -> 3; 0 nếu KHÔNG phải mục theo đời
static int section_age(const wchar_t *name)
{
    if (!wcsncmp(name, L"Đời ", 4)) return _wtoi(name + 4);
    if (!wcsncmp(name, L"Age ", 4)) return _wtoi(name + 4);
    return 0;
}
static int is_water_section(const wchar_t *name) { return !wcsncmp(name, L"Bản đồ nước", 11) || !wcsncmp(name, L"Water map", 9); }

static wchar_t g_dyn[48][1024]; // chuỗi dựng động cho 1 lần build
static int g_ndyn;
static wchar_t *dyn(void) { return g_ndyn < 48 ? g_dyn[g_ndyn++] : g_dyn[47]; }

// mốc lên đời: mục tiêu (giây) theo luật [d3kt][đời]
static const int AGE_TARGET[2][5] = {{0, 0, 570, 1020, 1680}, {0, 0, 540, 900, 1800}};
static void fmt_t(wchar_t *b, int s) { if (s < 0) wcscpy(b, L"—"); else swprintf(b, 16, L"%d:%02d", s / 60, s % 60); }
static int stats_on(void) { return g_stats && g_statsOverlay && g_rec.active && !g_manual; }

static int build_lines(OLine *L, int max, wchar_t *buf, int bufn)
{
    (void)buf; (void)bufn;
    int n = 0; g_ndyn = 0;
#define ADD(T, C, B) do { if (n < max) { L[n].t = (T); L[n].c = (C); L[n].bold = (B); n++; } } while (0)
    if (g_loadErr[0]) { wchar_t *b = dyn(); MultiByteToWideChar(CP_UTF8, 0, g_loadErr, -1, b, 1024); ADD(b, C_RED, 1); return n; }
    Page *c = find_civ(g_shownCiv);
    if (!c) {
        wchar_t *b = dyn();
        swprintf(b, 1024, TR(L"Chưa có tips cho dân tộc #%d (%ls: xem dân tộc khác)", L"No tips for civilization #%d (%ls: other civs)"), g_shownCiv, key_name(g_keyCiv));
        ADD(b, C_GREY, 0);
        return n;
    }
    // hết trận (thắng/thua): bảng tổng kết thay cho tips
    if (stats_on() && g_rec.finished && g_rec.result > 0) {
        StatRec *r = &g_rec;
        wchar_t *b = dyn(), t2[16], t3[16], t4[16], th[16];
        swprintf(b, 1024, TR(L"Tổng kết trận · %ls", L"Match summary · %ls"), r->result == 1 ? TR(L"Thắng", L"Victory") : TR(L"Thua", L"Defeat"));
        ADD(b, g_cTitle, 1);
        fmt_t(t2, r->ageAt[2]); fmt_t(t3, r->ageAt[3]); fmt_t(t4, r->ageAt[4]);
        b = dyn(); swprintf(b, 1024, TR(L"Đời 2 %ls · Đời 3 %ls · Đời 4 %ls · trận dài %d:%02d", L"Age 2 %ls · Age 3 %ls · Age 4 %ls · length %d:%02d"),
                            t2, t3, t4, r->lastT / 60, r->lastT % 60);
        ADD(b, g_cText, g_bold);
        int hs = r->housedTotal + (r->housedFrom >= 0 ? r->lastT - r->housedFrom : 0);
        fmt_t(th, hs);
        b = dyn(); swprintf(b, 1024, TR(L"Dân tối đa %d · bị chặn nhà %ls (%d lần)", L"Peak pop %d · housed %ls (%d times)"), r->maxPop, th, r->housedCount);
        ADD(b, g_cText, g_bold);
        int nGood = 0, nBad = 0;
        const int *tg = AGE_TARGET[r->d3kt != 0];
        for (int a = 2; a <= 4; a++) {
            int t = r->ageAt[a], av = r->avg[a];
            if (t < 0) continue;
            wchar_t ts[16], ds[16]; fmt_t(ts, t);
            b = dyn();
            if (av > 0) {
                fmt_t(ds, t <= av ? av - t : t - av);
                swprintf(b, 1024, t <= av ? TR(L"Đời %d lúc %ls, nhanh hơn trung bình %ls", L"Age %d at %ls, %ls faster than your average")
                                          : TR(L"Đời %d lúc %ls, chậm hơn trung bình %ls", L"Age %d at %ls, %ls slower than your average"), a, ts, ds);
            } else {
                fmt_t(ds, tg[a]);
                swprintf(b, 1024, TR(L"Đời %d lúc %ls (mục tiêu %ls)", L"Age %d at %ls (target %ls)"), a, ts, ds);
            }
            int good = av > 0 ? t <= av : t <= tg[a];
            ADD(b, good ? C_GREEN : C_RED, g_bold);
            if (good) nGood++; else nBad++;
        }
        if (hs >= 30) { b = dyn(); swprintf(b, 1024, TR(L"Cần cải thiện: bị chặn nhà %ls, xây nhà sớm hơn", L"To improve: housed for %ls, build houses earlier"), th); ADD(b, C_RED, g_bold); }
        else if (r->lastT > 600) ADD(TR(L"Làm tốt: hầu như KHÔNG bị chặn nhà", L"Well done: almost never housed"), C_GREEN, g_bold);
        b = dyn(); swprintf(b, 1024, TR(L"Xem đủ ở trang Thống kê của bộ cài · %ls: ẩn", L"Full details on the installer's Statistics page · %ls: hide"), key_name(g_keyToggle));
        ADD(b, C_GREY, 0);
        (void)nGood; (void)nBad;
        return n;
    }
    // tiêu đề
    if (g_manual) {
        wchar_t *b = dyn(); swprintf(b, 1024, TR(L"%ls   [xem thủ công · %ls: về dân của bạn]", L"%ls   [manual · %ls: back to your civ]"), c->title, key_name(g_keyHome));
        ADD(b, g_cTitle, 1);
    } else if (g_levelFlash && GetTickCount() < g_levelFlash) {
        wchar_t *b = dyn(); swprintf(b, 1024, TR(L"%ls   [Hướng dẫn: %ls · %ls · Shift+%ls đổi]", L"%ls   [Level: %ls · %ls · Shift+%ls to change]"),
                                     c->title, LEVEL_NAME[g_lang ? 1 : 0][g_level % 3],
                                     g_d3kt ? L"D3KT" : TR(L"luật tự do", L"open rules"), key_name(g_keyCorner));
        ADD(b, g_cTitle, 1);
    } else ADD(c->title, g_cTitle, 1);

    int age = g_manual ? 0 : cur_age();      // xem dân khác thì KHÔNG lọc theo đời
    if (g_showTraits) for (int i = 0; i < c->general.n; i++) ADD(c->general.text[i], g_cTrait, g_bold);

    // chọn mục theo đời: mục của đời hiện tại, nếu chưa tới thì mục sắp tới gần nhất
    int target = 0;
    if (g_onlyAge && age) {
        int best = 0, maxA = 0;
        for (int j = 0; j < c->nsub; j++) {
            int a = section_age(c->subName[j]);
            if (a > maxA) maxA = a;
            if (a >= age && (!best || a < best)) best = a;
        }
        target = best ? best : maxA;
    }
    int water = g_mapTips && is_water_map(map_type()); // tắt = KHÔNG bao giờ hiện mục nước
    for (int j = 0; j < c->nsub; j++) {
        int a = section_age(c->subName[j]);
        if (target && a && a != target) continue;
        if (is_water_section(c->subName[j]) && !water) continue;
        if (target && a > age && age) {
            wchar_t *b = dyn(); swprintf(b, 1024, TR(L"%ls (sắp tới)", L"%ls (next)"), c->subName[j]);
            ADD(b, g_cHead, 1);
        } else ADD(c->subName[j], g_cHead, 1);
        Block *bk = &c->sub[j];
        for (int i = 0; i < bk->n; i++) {
            const wchar_t *t = bk->text[i];
            if (is_upgrade_line(t)) {
                if (!g_showUpg) continue;
                if (g_hideDone && !g_manual) {
                    wchar_t *b = dyn();
                    if (!strip_done(t, b, 1024)) {
                        const wchar_t *colon = wcschr(t, L':');
                        int p = colon ? (int)(colon - t) + 1 : 0;
                        wcsncpy(b, t, p); b[p] = 0;
                        wcscat(b, TR(L" đã nâng hết", L" all done"));
                        ADD(b, g_cUnit, g_bold);
                    } else ADD(b, g_cText, g_bold);
                    continue;
                }
            }
            if (t[0] == L'!') ADD(t + 1, g_cUnit, 1); else ADD(t, g_cText, g_bold);
        }
    }

    // mốc của bạn: đời vừa lên so với trung bình, mục tiêu đời kế
    if (stats_on() && g_rec.lastT > 0) {
        StatRec *r = &g_rec;
        const int *tg = AGE_TARGET[r->d3kt != 0];
        int last = 0;
        for (int a = 2; a <= 4; a++) if (r->ageAt[a] >= 0) last = a;
        int nxt = r->prevAge >= 1 && r->prevAge < 4 ? r->prevAge + 1 : 0;
        int shown = 0;
        if (last) {
            wchar_t *b = dyn(), ts[16], ds[16]; int t = r->ageAt[last], av = r->avg[last];
            fmt_t(ts, t);
            if (av > 0) {
                fmt_t(ds, t <= av ? av - t : t - av);
                swprintf(b, 1024, t <= av ? TR(L"Mốc: Đời %d lúc %ls · nhanh hơn TB %ls", L"You: Age %d at %ls · %ls faster than avg")
                                          : TR(L"Mốc: Đời %d lúc %ls · chậm hơn TB %ls", L"You: Age %d at %ls · %ls slower than avg"), last, ts, ds);
                ADD(b, t <= av ? C_GREEN : C_RED, g_bold);
            } else {
                fmt_t(ds, tg[last]);
                swprintf(b, 1024, TR(L"Mốc: Đời %d lúc %ls (mục tiêu %ls)", L"You: Age %d at %ls (target %ls)"), last, ts, ds);
                ADD(b, t <= tg[last] ? C_GREEN : C_RED, g_bold);
            }
            shown = 1;
        }
        if (nxt >= 2) {
            wchar_t *b = dyn(), ts[16], as[16]; fmt_t(ts, tg[nxt]); fmt_t(as, r->avg[nxt]);
            if (r->avg[nxt] > 0) swprintf(b, 1024, TR(L"Đời %d: mục tiêu %ls · trung bình của bạn %ls", L"Age %d: target %ls · your average %ls"), nxt, ts, as);
            else swprintf(b, 1024, TR(L"Đời %d: mục tiêu %ls", L"Age %d: target %ls"), nxt, ts);
            ADD(b, C_GREY, g_bold);
            shown = 1;
        }
        (void)shown;
    }

    // đối thủ
    if (g_enemyInfo && !g_manual) {
        Enemy e[8]; int ne = enemies(e, 8);
        if (ne) {
            ADD(TR(L"Đối thủ:", L"Enemies:"), g_cHead, 1);
            for (int i = 0; i < ne; i++) {
                Page *f = find_in(g_foes, g_nfoes, e[i].civ);
                Page *cv = find_civ(e[i].civ);
                const wchar_t *cn = f ? f->title : cv ? cv->title : L"?";
                wchar_t *b = dyn();
                if (f && f->general.n) swprintf(b, 1024, L"%ls (%ls): %ls", e[i].name, cn, f->general.text[0]);
                else swprintf(b, 1024, L"%ls (%ls)", e[i].name, cn);
                ADD(b, g_cTrait, g_bold);
            }
        }
    }
    return n;
#undef ADD
}

static void build_image(int sw, int sh)
{
    free(g_img); g_img = NULL; g_iw = g_ih = 0;
    g_builtFor_w = sw; g_builtFor_h = sh;
    if (!g_visible || sw < 200 || sh < 150) return;

    int fs = g_font > 0 ? g_font : (sh / 74 < 10 ? 10 : sh / 74);
    int width = fs * g_widthCh; if (width > sw * 60 / 100) width = sw * 60 / 100;
    int pad = fs / 2 + 1;

    OLine lines[MAXLINES * 8]; wchar_t tmp[512];
    int n = build_lines(lines, MAXLINES * 8, tmp, 512);

    HDC dc = CreateCompatibleDC(NULL);
    HFONT fN = CreateFontW(-fs, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, 0, 0, NONANTIALIASED_QUALITY, 0, g_fontName);
    HFONT fB = CreateFontW(-fs, 0, 0, 0, FW_BOLD, 0, 0, 0, DEFAULT_CHARSET, 0, 0, NONANTIALIASED_QUALITY, 0, g_fontName);
    int textW = width - 2 * pad, heights[MAXLINES * 8], total = pad;
    for (int i = 0; i < n; i++) {
        SelectObject(dc, lines[i].bold ? fB : fN);
        RECT r = {0, 0, textW, 0};
        DrawTextW(dc, lines[i].t[0] ? lines[i].t : L" ", -1, &r, DT_CALCRECT | DT_WORDBREAK | DT_NOPREFIX);
        heights[i] = lines[i].t[0] ? (r.bottom - r.top) : fs / 2;
        total += heights[i];
    }
    total += pad;
    int height = total;
    int topBar = sh / 26 + 4, bottomPanel = sh * 22 / 100;
    if (height > sh - topBar - bottomPanel - 8) height = sh - topBar - bottomPanel - 8;
    if (height < 30) { DeleteObject(fN); DeleteObject(fB); DeleteDC(dc); return; }

    BITMAPINFO bi = {0};
    bi.bmiHeader.biSize = sizeof bi.bmiHeader; bi.bmiHeader.biWidth = width; bi.bmiHeader.biHeight = -height;
    bi.bmiHeader.biPlanes = 1; bi.bmiHeader.biBitCount = 32; bi.bmiHeader.biCompression = BI_RGB;
    uint32_t *px = NULL;
    HBITMAP bmp = CreateDIBSection(dc, &bi, DIB_RGB_COLORS, (void **)&px, NULL, 0);
    if (!bmp) { DeleteObject(fN); DeleteObject(fB); DeleteDC(dc); return; }
    HGDIOBJ oldBmp = SelectObject(dc, bmp);
    const uint32_t KEY = 0x00030201;
    for (int i = 0; i < width * height; i++) px[i] = KEY;
    SetBkMode(dc, TRANSPARENT);
    UINT align = (g_corner & 1) ? DT_RIGHT : DT_LEFT;
    int y = pad;
    static const int off[8][2] = {{-1,0},{1,0},{0,-1},{0,1},{-1,-1},{1,1},{-1,1},{1,-1}};
    for (int i = 0; i < n && y < height - pad; i++) {
        SelectObject(dc, lines[i].bold ? fB : fN);
        const wchar_t *t = lines[i].t;
        SetTextColor(dc, C_BLACK);
        for (int k = 0; k < (g_outline ? 8 : 0); k++) {
            RECT r = {pad + off[k][0], y + off[k][1], pad + textW + off[k][0], y + heights[i] + off[k][1]};
            DrawTextW(dc, t, -1, &r, DT_WORDBREAK | DT_NOPREFIX | align);
        }
        SetTextColor(dc, lines[i].c);
        RECT r = {pad, y, pad + textW, y + heights[i]};
        DrawTextW(dc, t, -1, &r, DT_WORDBREAK | DT_NOPREFIX | align);
        y += heights[i];
    }
    GdiFlush();

    g_img = (uint32_t *)malloc((size_t)width * height * 4);
    for (int yy = 0; yy < height; yy++)
        for (int xx = 0; xx < width; xx++) {
            uint32_t p = px[yy * width + xx] & 0xFFFFFF;
            if (p != KEY) g_img[yy * width + xx] = 0x01000000 | p;
            else g_img[yy * width + xx] = 0;
        }
    g_iw = width; g_ih = height;
    g_ix = (g_corner & 1) ? sw - width - g_marginX : g_marginX;
    g_iy = (g_corner & 2) ? sh - bottomPanel - height - g_marginY : topBar + g_marginY;
    if (g_iy < 0) g_iy = 0;
    if (g_ix < 0) g_ix = 0;

    SelectObject(dc, oldBmp); DeleteObject(bmp);
    DeleteObject(fN); DeleteObject(fB); DeleteDC(dc);
}


/* ====================================================================== */
/*  6. Hook DirectDraw                                                     */
/* ====================================================================== */
typedef HRESULT(WINAPI *DDCreate_t)(GUID *, void **, void *);
typedef HRESULT(WINAPI *QI_t)(void *, const GUID *, void **);
typedef HRESULT(WINAPI *CreateSurface_t)(void *, void *, void **, void *);
typedef ULONG(WINAPI *Release_t)(void *);
typedef HRESULT(WINAPI *Blt_t)(void *, RECT *, void *, RECT *, DWORD, void *);
typedef HRESULT(WINAPI *BltFast_t)(void *, DWORD, DWORD, void *, RECT *, DWORD);
typedef HRESULT(WINAPI *Flip_t)(void *, void *, DWORD);
typedef HRESULT(WINAPI *Lock_t)(void *, RECT *, void *, DWORD, HANDLE);
typedef HRESULT(WINAPI *Unlock_t)(void *, void *);
typedef HRESULT(WINAPI *GetDC_t)(void *, HDC *);
typedef HRESULT(WINAPI *ReleaseDC_t)(void *, HDC);
typedef HRESULT(WINAPI *GetPalette_t)(void *, void **);
typedef HRESULT(WINAPI *PalGetEntries_t)(void *, DWORD, DWORD, DWORD, PALETTEENTRY *);

static DDCreate_t o_DDCreate;
typedef struct { void **vt; QI_t qi; CreateSurface_t cs; } DDVt;
static DDVt g_ddvt[8]; static int g_nddvt;

static void **g_svt; // vtable surface đã hook
static Release_t o_Release; static Blt_t o_Blt; static BltFast_t o_BltFast; static Flip_t o_Flip;
static Lock_t o_Lock; static Unlock_t o_Unlock; static GetDC_t o_GetDC; static ReleaseDC_t o_ReleaseDC;

static void *g_primary;
static CRITICAL_SECTION g_cs;
static int g_busy;            // game đang Lock/GetDC primary
static int g_shown;           // overlay đang nằm trên primary
static uint8_t *g_save; static int g_sx, g_sy, g_sw, g_sh, g_sbpp; // vùng đã lưu

static void patch(void **slot, void *fn)
{
    DWORD old;
    VirtualProtect(slot, sizeof(void *), PAGE_EXECUTE_READWRITE, &old);
    *slot = fn;
    VirtualProtect(slot, sizeof(void *), old, &old);
}

typedef struct { uint8_t *mem; int pitch, bpp, w, h; } LockInfo;
static int lock_primary(LockInfo *li)
{
    uint8_t desc[124] = {0};
    *(DWORD *)desc = 108;
    if (o_Lock(g_primary, NULL, desc, 1 /*DDLOCK_WAIT*/, NULL) != 0) return 0;
    li->h = *(DWORD *)(desc + 8); li->w = *(DWORD *)(desc + 12);
    li->pitch = *(LONG *)(desc + 16); li->mem = *(uint8_t **)(desc + 36);
    li->bpp = *(DWORD *)(desc + 84);
    if (!li->bpp) li->bpp = 8;
    if (!li->mem) { o_Unlock(g_primary, NULL); return 0; }
    return 1;
}

// Gỡ overlay: trả lại các pixel game đã lưu
static void remove_overlay(void)
{
    if (!g_shown || !g_primary) return;
    LockInfo li;
    if (!lock_primary(&li)) { g_shown = 0; return; }
    if (li.bpp == g_sbpp && g_sx + g_sw <= li.w && g_sy + g_sh <= li.h) {
        int bpx = g_sbpp / 8;
        for (int y = 0; y < g_sh; y++)
            memcpy(li.mem + (size_t)(g_sy + y) * li.pitch + g_sx * bpx, g_save + (size_t)y * g_sw * bpx, g_sw * bpx);
    }
    o_Unlock(g_primary, NULL);
    g_shown = 0;
}

static uint8_t g_palIdx[8]; static uint8_t g_dark[256]; static PALETTEENTRY g_lastPal[256]; static int g_palOk;
static uint8_t nearest(PALETTEENTRY *pal, int r, int g, int b)
{
    int best = 0, bd = 1 << 30;
    for (int i = 0; i < 256; i++) {
        int dr = pal[i].peRed - r, dg = pal[i].peGreen - g, db = pal[i].peBlue - b;
        int d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
        if (d < bd) { bd = d; best = i; }
    }
    return (uint8_t)best;
}
static int g_ncols; static uint32_t g_cols[16];
static void refresh_palette(void)
{
    void *pal = NULL; PALETTEENTRY pe[256];
    void **vt = *(void ***)g_primary;
    if (((GetPalette_t)vt[20])(g_primary, &pal) != 0 || !pal) { g_palOk = 0; return; }
    void **pvt = *(void ***)pal;
    int ok = ((PalGetEntries_t)pvt[4])(pal, 0, 0, 256, pe) == 0;
    ((Release_t)pvt[2])(pal);
    if (!ok) { g_palOk = 0; return; }
    if (g_palOk && !memcmp(pe, g_lastPal, sizeof pe)) return;
    memcpy(g_lastPal, pe, sizeof pe);
    for (int i = 0; i < 256; i++) // bảng làm tối ~45%
        g_dark[i] = nearest(pe, pe[i].peRed * 45 / 100, pe[i].peGreen * 45 / 100, pe[i].peBlue * 45 / 100);
    g_ncols = 0; // cache màu chữ -> index sẽ dựng lại
    g_palOk = 1;
}
static uint8_t col_index(uint32_t bgr)
{
    for (int i = 0; i < g_ncols; i++) if (g_cols[i] == bgr) return g_palIdx[i];
    uint8_t idx = nearest(g_lastPal, (bgr >> 16) & 0xFF, (bgr >> 8) & 0xFF, bgr & 0xFF); // pixel DIB = 0x00RRGGBB
    if (g_ncols < 8) { g_cols[g_ncols] = bgr; g_palIdx[g_ncols++] = idx; }
    return idx;
}

// Game đổi bảng màu sau khi chữ đã vẽ (lúc vừa vào trận): mã màu cũ trỏ sang màu khác -> phải vẽ lại.
// Chỉ báo khi màu chữ lệch rõ, vì game có thể đổi vài màu liên tục (nước động).
static int col_dist(const PALETTEENTRY *e, uint32_t c)
{
    int dr = e->peRed - (int)((c >> 16) & 0xFF), dg = e->peGreen - (int)((c >> 8) & 0xFF), db = e->peBlue - (int)(c & 0xFF);
    return dr * dr * 3 + dg * dg * 4 + db * db * 2;
}
static int palette_stale(void)
{
    static DWORD last;
    DWORD now = GetTickCount();
    if (g_sbpp != 8 || !g_palOk || now - last < 100) return 0;
    last = now;
    void *pal = NULL; PALETTEENTRY pe[256];
    void **vt = *(void ***)g_primary;
    if (((GetPalette_t)vt[20])(g_primary, &pal) != 0 || !pal) return 0;
    void **pvt = *(void ***)pal;
    int ok = ((PalGetEntries_t)pvt[4])(pal, 0, 0, 256, pe) == 0;
    ((Release_t)pvt[2])(pal);
    if (!ok || !memcmp(pe, g_lastPal, sizeof pe)) return 0;
    for (int i = 0; i < g_ncols; i++) {
        uint32_t c = g_cols[i];
        int best = nearest(pe, (c >> 16) & 0xFF, (c >> 8) & 0xFF, c & 0xFF);
        if (col_dist(&pe[g_palIdx[i]], c) > col_dist(&pe[best], c) + 9 * 16 * 16) return 1;
    }
    return 0;
}

// Vẽ overlay: lưu vùng nền rồi ghi pixel overlay
static inline void put_px(uint8_t *row, int x, uint32_t p, int bpp)
{
    if ((p >> 24) != 1) return; // chỉ vẽ pixel chữ (KHÔNG nền)
    uint32_t c = p & 0xFFFFFF;
    if (bpp == 8) row[x] = col_index(c);
    else if (bpp == 32) ((uint32_t *)row)[x] = c;
    else { int r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
           ((uint16_t *)row)[x] = (uint16_t)(((r >> 3) << 11) | ((g >> 2) << 5) | (b >> 3)); }
}

static int should_show(void)
{
    if (!g_visible || g_hiddenThisMatch || !in_match()) return 0;
    int civ = g_manual ? g_manual : my_civ();
    if (civ != g_shownCiv) { g_shownCiv = civ; InterlockedExchange(&g_dirty, 1); }
    return g_shownCiv != 0;
}

// Vẽ overlay đầy đủ: lưu vùng nền rồi ghi pixel chữ
static void draw_overlay(void)
{
    if (!g_primary || g_busy || g_shown) return;
    if (!should_show()) return;
    LockInfo li;
    if (!lock_primary(&li)) return;
    if (g_dirty || li.w != g_builtFor_w || li.h != g_builtFor_h) {
        InterlockedExchange(&g_dirty, 0);
        o_Unlock(g_primary, NULL);
        build_image(li.w, li.h);
        if (!lock_primary(&li)) return;
    }
    if (!g_img || (li.bpp != 8 && li.bpp != 16 && li.bpp != 32)) { o_Unlock(g_primary, NULL); return; }
    if (li.bpp == 8) { o_Unlock(g_primary, NULL); refresh_palette(); if (!g_palOk) return; if (!lock_primary(&li)) return; }

    int w = g_iw, h = g_ih;
    if (g_ix + w > li.w) w = li.w - g_ix;
    if (g_iy + h > li.h) h = li.h - g_iy;
    if (w <= 0 || h <= 0) { o_Unlock(g_primary, NULL); return; }
    int bpx = li.bpp / 8;
    free(g_save);
    g_save = (uint8_t *)malloc((size_t)w * h * bpx);
    g_sx = g_ix; g_sy = g_iy; g_sw = w; g_sh = h; g_sbpp = li.bpp;
    for (int y = 0; y < h; y++) {
        uint8_t *row = li.mem + (size_t)(g_iy + y) * li.pitch;
        memcpy(g_save + (size_t)y * w * bpx, row + g_ix * bpx, w * bpx);
        const uint32_t *src = g_img + (size_t)y * g_iw;
        for (int x = 0; x < w; x++) if (src[x]) put_px(row, g_ix + x, src[x], li.bpp);
    }
    o_Unlock(g_primary, NULL);
    g_shown = 1;
}

// Game vừa vẽ vào vùng (x,y,w,h) của primary: cập nhật nền đã lưu cho phần giao
// với overlay và vẽ lại chữ ngay tại đó — KHÔNG gỡ overlay nên KHÔNG chớp.
static void refresh_area(int x, int y, int w, int h)
{
    int x0 = x > g_sx ? x : g_sx, y0 = y > g_sy ? y : g_sy;
    int x1 = x + w < g_sx + g_sw ? x + w : g_sx + g_sw, y1 = y + h < g_sy + g_sh ? y + h : g_sy + g_sh;
    if (x0 >= x1 || y0 >= y1) return;
    LockInfo li;
    if (!lock_primary(&li)) return;
    if (li.bpp != g_sbpp || g_sx + g_sw > li.w || g_sy + g_sh > li.h) { o_Unlock(g_primary, NULL); g_shown = 0; return; }
    int bpx = li.bpp / 8;
    for (int yy = y0; yy < y1; yy++) {
        uint8_t *row = li.mem + (size_t)yy * li.pitch;
        uint8_t *sv = g_save + (size_t)(yy - g_sy) * g_sw * bpx;
        memcpy(sv + (x0 - g_sx) * bpx, row + x0 * bpx, (x1 - x0) * bpx);
        const uint32_t *src = g_img + (size_t)(yy - g_iy) * g_iw - g_ix;
        for (int xx = x0; xx < x1; xx++) if (src[xx]) put_px(row, xx, src[xx], li.bpp);
    }
    o_Unlock(g_primary, NULL);
}

static int hits(int x, int y, int w, int h)
{
    if (!g_shown) return 0;
    return !(x >= g_sx + g_sw || y >= g_sy + g_sh || x + w <= g_sx || y + h <= g_sy);
}

/* ---- thống kê gọi hàm (ghi log định kỳ) ---- */
static LONG c_blt, c_bltf, c_flip, c_lock, c_dc, c_stamp;
static DWORD c_t0;
static void stats_tick(void)
{
    DWORD now = GetTickCount();
    if (!c_t0) c_t0 = now;
    if (now - c_t0 >= 20000) {
        static int n;
        if (n++ < 6) logf_("20s: Blt=%ld (stamp=%ld) BltFast=%ld Flip=%ld Lock=%ld GetDC=%ld shown=%d", c_blt, c_stamp, c_bltf, c_flip, c_lock, c_dc, g_shown);
        c_blt = c_bltf = c_flip = c_lock = c_dc = c_stamp = 0; c_t0 = now;
    }
}

// sau khi game vẽ xong vào primary
static void after_paint(int full, int x, int y, int w, int h)
{
    if (!g_shown) { draw_overlay(); return; }
    if (g_dirty || !should_show()) { remove_overlay(); draw_overlay(); return; }
    if (full) refresh_area(g_sx, g_sy, g_sw, g_sh);
    else refresh_area(x, y, w, h);
}


/* ---- chèn chữ vào ảnh nguồn trước khi game blt lên màn hình (chống chớp) ---- */
static int lock_surf(void *surf, LockInfo *li)
{
    uint8_t desc[124] = {0};
    *(DWORD *)desc = 108;
    if (o_Lock(surf, NULL, desc, 1, NULL) != 0) return 0;
    li->h = *(DWORD *)(desc + 8); li->w = *(DWORD *)(desc + 12);
    li->pitch = *(LONG *)(desc + 16); li->mem = *(uint8_t **)(desc + 36);
    li->bpp = *(DWORD *)(desc + 84);
    if (!li->bpp) li->bpp = 8;
    if (!li->mem) { o_Unlock(surf, NULL); return 0; }
    return 1;
}
static uint8_t *g_stBuf; static size_t g_stCap;
static void *g_stSurf; static int g_stX, g_stY, g_stW, g_stH, g_stBpx;

static int stamp_src(RECT *dr, void *src, RECT *sr)
{
    if (!g_img || !g_save) return 0;
    LockInfo li;
    if (!lock_surf(src, &li)) return 0;
    RECT S = sr ? *sr : (RECT){0, 0, li.w, li.h};
    RECT D = dr ? *dr : (RECT){0, 0, g_builtFor_w, g_builtFor_h};
    int ok = li.bpp == g_sbpp && (S.right - S.left) == (D.right - D.left) && (S.bottom - S.top) == (D.bottom - D.top)
             && S.left >= 0 && S.top >= 0 && S.right <= li.w && S.bottom <= li.h;
    int x0 = D.left > g_sx ? D.left : g_sx, y0 = D.top > g_sy ? D.top : g_sy;
    int x1 = D.right < g_sx + g_sw ? D.right : g_sx + g_sw, y1 = D.bottom < g_sy + g_sh ? D.bottom : g_sy + g_sh;
    if (!ok || x0 >= x1 || y0 >= y1) { o_Unlock(src, NULL); return 0; }
    int bpx = li.bpp / 8, w = x1 - x0, h = y1 - y0;
    size_t need = (size_t)w * h * bpx;
    if (need > g_stCap) { free(g_stBuf); g_stBuf = (uint8_t *)malloc(need); g_stCap = g_stBuf ? need : 0; }
    if (!g_stBuf) { o_Unlock(src, NULL); return 0; }
    int sx0 = S.left + (x0 - D.left), sy0 = S.top + (y0 - D.top);
    for (int yy = 0; yy < h; yy++) {
        uint8_t *row = li.mem + (size_t)(sy0 + yy) * li.pitch;           // dòng trong ảnh nguồn
        uint8_t *px = row + (size_t)sx0 * bpx;
        memcpy(g_stBuf + (size_t)yy * w * bpx, px, w * bpx);            // sao lưu ảnh nguồn
        memcpy(g_save + ((size_t)(y0 + yy - g_sy) * g_sw + (x0 - g_sx)) * bpx, px, w * bpx); // nền thật dưới chữ
        const uint32_t *img = g_img + (size_t)(y0 + yy - g_iy) * g_iw;
        for (int xx = 0; xx < w; xx++) { uint32_t p = img[x0 + xx - g_ix]; if (p) put_px(row, sx0 + xx, p, li.bpp); }
    }
    o_Unlock(src, NULL);
    g_stSurf = src; g_stX = sx0; g_stY = sy0; g_stW = w; g_stH = h; g_stBpx = bpx;
    return 1;
}
static void unstamp_src(void)
{
    LockInfo li;
    if (!g_stSurf || !lock_surf(g_stSurf, &li)) { g_stSurf = NULL; return; }
    for (int yy = 0; yy < g_stH; yy++)
        memcpy(li.mem + (size_t)(g_stY + yy) * li.pitch + (size_t)g_stX * g_stBpx, g_stBuf + (size_t)yy * g_stW * g_stBpx, g_stW * g_stBpx);
    o_Unlock(g_stSurf, NULL);
    g_stSurf = NULL;
}

/* ---- hook surface ---- */
static ULONG WINAPI h_Release(void *s)
{
    if (s != g_primary) return o_Release(s);
    EnterCriticalSection(&g_cs);
    ULONG r = o_Release(s);
    if (r == 0) { g_primary = NULL; g_shown = 0; g_busy = 0; logf_("primary released"); }
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_Blt(void *s, RECT *dr, void *src, RECT *sr, DWORD fl, void *fx)
{
    if (s != g_primary) return o_Blt(s, dr, src, sr, fl, fx);
    EnterCriticalSection(&g_cs);
    c_blt++; stats_tick();
    HRESULT r;
    if (g_shown && palette_stale()) { InterlockedExchange(&g_dirty, 1); logf_("bang mau doi -> to mau lai"); }
    // đường chính: chữ đi cùng khung hình trong 1 lần blt -> KHÔNG khung hình thiếu chữ
    if (g_shown && !g_dirty && src && *(void ***)src == g_svt && should_show() && !g_dirty && stamp_src(dr, src, sr)) {
        r = o_Blt(s, dr, src, sr, fl, fx);
        unstamp_src();
        c_stamp++;
    } else {
        r = o_Blt(s, dr, src, sr, fl, fx);
        if (dr) after_paint(0, dr->left, dr->top, dr->right - dr->left, dr->bottom - dr->top);
        else after_paint(1, 0, 0, 0, 0);
    }
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_BltFast(void *s, DWORD x, DWORD y, void *src, RECT *sr, DWORD tr)
{
    if (s != g_primary) return o_BltFast(s, x, y, src, sr, tr);
    EnterCriticalSection(&g_cs);
    c_bltf++; stats_tick();
    HRESULT r = o_BltFast(s, x, y, src, sr, tr);
    if (sr) after_paint(0, x, y, sr->right - sr->left, sr->bottom - sr->top);
    else after_paint(1, 0, 0, 0, 0);
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_Flip(void *s, void *t, DWORD fl)
{
    if (s != g_primary) return o_Flip(s, t, fl);
    EnterCriticalSection(&g_cs);
    c_flip++; stats_tick();
    remove_overlay();
    HRESULT r = o_Flip(s, t, fl);
    draw_overlay();
    LeaveCriticalSection(&g_cs);
    return r;
}
static int g_lockHit; static RECT g_lockRc;
static HRESULT WINAPI h_Lock(void *s, RECT *rc, void *d, DWORD fl, HANDLE e)
{
    if (s != g_primary) return o_Lock(s, rc, d, fl, e);
    EnterCriticalSection(&g_cs);
    c_lock++; stats_tick();
    // game có thể đọc pixel đang hiển thị -> gỡ chữ nếu vùng lock chạm overlay
    g_lockHit = !rc || hits(rc->left, rc->top, rc->right - rc->left, rc->bottom - rc->top);
    if (g_lockHit) remove_overlay();
    HRESULT r = o_Lock(s, rc, d, fl, e);
    if (r == 0) g_busy = 1;
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_Unlock(void *s, void *rc)
{
    if (s != g_primary) return o_Unlock(s, rc);
    EnterCriticalSection(&g_cs);
    HRESULT r = o_Unlock(s, rc);
    g_busy = 0;
    if (g_lockHit || !g_shown) draw_overlay();
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_GetDC(void *s, HDC *dc)
{
    if (s != g_primary) return o_GetDC(s, dc);
    EnterCriticalSection(&g_cs);
    c_dc++; stats_tick();
    remove_overlay();
    HRESULT r = o_GetDC(s, dc);
    if (r == 0) g_busy = 1;
    LeaveCriticalSection(&g_cs);
    return r;
}
static HRESULT WINAPI h_ReleaseDC(void *s, HDC dc)
{
    if (s != g_primary) return o_ReleaseDC(s, dc);
    EnterCriticalSection(&g_cs);
    HRESULT r = o_ReleaseDC(s, dc);
    g_busy = 0;
    draw_overlay();
    LeaveCriticalSection(&g_cs);
    return r;
}

static void hook_surface(void *surf)
{
    void **vt = *(void ***)surf;
    if (vt == g_svt) return;
    if (g_svt) { logf_("WARN: primary vtable khac (%p vs %p), bo qua", vt, g_svt); return; }
    g_svt = vt;
    o_Release = (Release_t)vt[2];   patch(&vt[2], h_Release);
    o_Blt = (Blt_t)vt[5];           patch(&vt[5], h_Blt);
    o_BltFast = (BltFast_t)vt[7];   patch(&vt[7], h_BltFast);
    o_Flip = (Flip_t)vt[11];        patch(&vt[11], h_Flip);
    o_GetDC = (GetDC_t)vt[17];      patch(&vt[17], h_GetDC);
    o_Lock = (Lock_t)vt[25];        patch(&vt[25], h_Lock);
    o_ReleaseDC = (ReleaseDC_t)vt[26]; patch(&vt[26], h_ReleaseDC);
    o_Unlock = (Unlock_t)vt[32];    patch(&vt[32], h_Unlock);
    logf_("hooked surface vtable %p", vt);
}

/* ---- hook IDirectDraw ---- */
static DDVt *find_ddvt(void *dd)
{
    void **vt = *(void ***)dd;
    for (int i = 0; i < g_nddvt; i++) if (g_ddvt[i].vt == vt) return &g_ddvt[i];
    return NULL;
}
static void hook_dd(void *dd);

static HRESULT WINAPI h_CreateSurface(void *dd, void *desc, void **out, void *u)
{
    DDVt *v = find_ddvt(dd);
    HRESULT r = v->cs(dd, desc, out, u);
    if (r == 0 && desc && out && *out) {
        DWORD caps = *(DWORD *)((uint8_t *)desc + 104);
        if (caps & 0x200 /*DDSCAPS_PRIMARYSURFACE*/) {
            EnterCriticalSection(&g_cs);
            hook_surface(*out);
            g_primary = *out; g_shown = 0; g_busy = 0;
            InterlockedExchange(&g_dirty, 1);
            LeaveCriticalSection(&g_cs);
            logf_("primary surface created %p", *out);
        }
    }
    return r;
}
static HRESULT WINAPI h_DDQI(void *dd, const GUID *riid, void **out)
{
    DDVt *v = find_ddvt(dd);
    HRESULT r = v->qi(dd, riid, out);
    if (r == 0 && out && *out) {
        static const GUID IID_DD2 = {0xB3A6F3E0, 0x2B43, 0x11CF, {0xA2, 0xDE, 0x00, 0xAA, 0x00, 0xB9, 0x33, 0x56}};
        static const GUID IID_DD4 = {0x9C59509A, 0x39BD, 0x11D1, {0x8C, 0x4A, 0x00, 0xC0, 0x4F, 0xD9, 0x30, 0xC5}};
        static const GUID IID_DD7 = {0x15E65EC0, 0x3B9C, 0x11D2, {0xB9, 0x2F, 0x00, 0x60, 0x97, 0x97, 0xEA, 0x5B}};
        if (!memcmp(riid, &IID_DD2, sizeof(GUID)) || !memcmp(riid, &IID_DD4, sizeof(GUID)) || !memcmp(riid, &IID_DD7, sizeof(GUID))) hook_dd(*out);
    }
    return r;
}
static void hook_dd(void *dd)
{
    if (find_ddvt(dd) || g_nddvt >= 8) return;
    void **vt = *(void ***)dd;
    DDVt *v = &g_ddvt[g_nddvt];
    v->vt = vt; v->qi = (QI_t)vt[0]; v->cs = (CreateSurface_t)vt[6];
    g_nddvt++;
    patch(&vt[0], h_DDQI);
    patch(&vt[6], h_CreateSurface);
    logf_("hooked IDirectDraw vtable %p", vt);
}
static HRESULT WINAPI h_DDCreate(GUID *g, void **out, void *u)
{
    HRESULT r = o_DDCreate(g, out, u);
    logf_("DirectDrawCreate -> %08lx", (unsigned long)r);
    if (r == 0 && out && *out) hook_dd(*out);
    return r;
}

static int hook_iat(void)
{
    uint8_t *base = (uint8_t *)GetModuleHandleW(NULL);
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(base + ((IMAGE_DOS_HEADER *)base)->e_lfanew);
    IMAGE_DATA_DIRECTORY dir = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if (!dir.VirtualAddress) return 0;
    for (IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(base + dir.VirtualAddress); d->Name; d++) {
        if (_stricmp((char *)base + d->Name, "ddraw.dll")) continue;
        IMAGE_THUNK_DATA *names = (IMAGE_THUNK_DATA *)(base + (d->OriginalFirstThunk ? d->OriginalFirstThunk : d->FirstThunk));
        IMAGE_THUNK_DATA *iat = (IMAGE_THUNK_DATA *)(base + d->FirstThunk);
        for (; names->u1.AddressOfData; names++, iat++) {
            if (IMAGE_SNAP_BY_ORDINAL(names->u1.Ordinal)) continue;
            IMAGE_IMPORT_BY_NAME *ibn = (IMAGE_IMPORT_BY_NAME *)(base + names->u1.AddressOfData);
            if (strcmp((char *)ibn->Name, "DirectDrawCreate")) continue;
            o_DDCreate = (DDCreate_t)iat->u1.Function;
            patch((void **)&iat->u1.Function, h_DDCreate);
            return 1;
        }
    }
    return 0;
}

/* ====================================================================== */
/*  Sửa lỗi mất click chuột phải khi click nhanh / vừa rê vừa click       */
/* ====================================================================== */
//  Hai nguyên nhân, vá cả hai trong bộ nhớ (file game KHÔNG đổi):
//  1. Game ra lệnh đi / cắm cờ lúc NHẢ chuột phải (0x51ca10, bản đồ chính), và chỉ khi trạng thái
//     nút [view+0xec] là 1/2. Nếu lúc giữ nút chuột lệch > 10px (0x454990), game coi là "kéo"
//     (trạng thái 3) và bỏ lệnh => rê chuột nhanh trong lúc click là mất lệnh.
//     Vá 0x51cade: "cmp al,1; je; cmp al,2; je" -> "dec al; cmp al,2; jbe" (nhận 1, 2, 3).
//     Kéo chuột phải khi KHÔNG chọn quân vẫn như cũ (nhánh [view+0x168] xử lý trước đó).
//  2. Cửa sổ có CS_DBLCLKS: click phải lần 2 trong thời gian double-click bị Windows đổi thành
//     WM_RBUTTONDBLCLK, bộ phân phối chuột (0x453f00) đưa sang handler double-click thay vì
//     "nhấn chuột". Vá ô 0x206 của bảng nhảy 0x45427c sang nhánh WM_RBUTTONDOWN.
//  Double-click chuột trái (chọn cùng loại) giữ nguyên.
typedef struct { uintptr_t addr; int len; const uint8_t *orig, *fix; } BytePatch;
static const uint8_t RC1_ORIG[] = {0x3c, 0x01, 0x74, 0x0f, 0x3c, 0x02, 0x74, 0x0b};
static const uint8_t RC1_FIX[]  = {0xfe, 0xc8, 0x3c, 0x02, 0x76, 0x0d, 0x90, 0x90};
static const uint8_t RC2_ORIG[] = {0x6d, 0x41, 0x45, 0x00}; // 0x45416d: push 2; call [vt+0x7c]
static const uint8_t RC2_FIX[]  = {0x23, 0x41, 0x45, 0x00}; // 0x454123: push 2; call [vt+0x70]
static const BytePatch RCLICK[] = {
    {0x51cade, sizeof RC1_ORIG, RC1_ORIG, RC1_FIX},
    {0x45427c + 6 * 4, sizeof RC2_ORIG, RC2_ORIG, RC2_FIX},
};
// Tắt F1: hàm phím 0x5084f0 thấy F1 (0x70) thì mở trợ giúp của màn hình hiện tại. Vá 0x50853b:
// "je 0x508546" (mở trợ giúp) -> "je 0x50858d" (coi như đã xử lý). Nút ? và Trợ giúp trong menu vẫn dùng được.
// Phím của mod đọc bằng GetAsyncKeyState nên vẫn đặt được là F1.
static const uint8_t F1_ORIG[] = {0x83, 0xf8, 0x70, 0x74, 0x09};
static const uint8_t F1_FIX[]  = {0x83, 0xf8, 0x70, 0x74, 0x50};
static const BytePatch BLOCKF1[] = {{0x508538, sizeof F1_ORIG, F1_ORIG, F1_FIX}};

static void apply_patches(const char *name, const BytePatch *list, size_t n, int on, int *applied)
{
    if (*applied == on) return;
    for (size_t i = 0; i < n; i++) {
        const BytePatch *bp = &list[i];
        uint8_t cur[16];
        if (!rd(bp->addr, cur, bp->len)) continue;
        int isOrig = !memcmp(cur, bp->orig, bp->len), isFix = !memcmp(cur, bp->fix, bp->len);
        if (!isOrig && !isFix) { // KHÔNG phải bản EMPIRESX HD đã biết: KHÔNG đụng vào
            if (*applied == -1) logf_("%s: bo qua %08x (byte khong khop)", name, (unsigned)bp->addr);
            continue;
        }
        const uint8_t *want = on ? bp->fix : bp->orig;
        if (memcmp(cur, want, bp->len)) {
            DWORD old;
            if (VirtualProtect((void *)bp->addr, bp->len, PAGE_EXECUTE_READWRITE, &old)) {
                if (bp->len == 4) InterlockedExchange((volatile LONG *)bp->addr, *(const LONG *)want);
                else memcpy((void *)bp->addr, want, bp->len);
                VirtualProtect((void *)bp->addr, bp->len, old, &old);
                FlushInstructionCache(GetCurrentProcess(), (void *)bp->addr, bp->len);
            }
        }
        logf_("%s=%d @%08x", name, on, (unsigned)bp->addr);
    }
    *applied = on;
}
static void apply_game_patches(void)
{
    static int rc = -1, f1 = -1;
    apply_patches("fix_rclick", RCLICK, sizeof RCLICK / sizeof RCLICK[0], g_fixRClick, &rc);
    apply_patches("block_f1", BLOCKF1, sizeof BLOCKF1 / sizeof BLOCKF1[0], g_blockF1, &f1);
}

/* ====================================================================== */
/*  Luật D3KT: tự đặt cài đặt khi lập trận offline (chơi đơn)              */
/* ====================================================================== */
//  Hill Country, Conquest, tài nguyên và đời bắt đầu Default, KHÔNG lộ bản đồ, KHÔNG full công nghệ.
//  Cỡ bản đồ KHÔNG thuộc luật nên để nguyên. Phòng chơi mạng (XArena) đã được đặt sẵn: KHÔNG đụng vào.
//  Màn hình lập trận (0x489300) tự đặt mặc định mỗi lần mở (0x48a000), rồi bản HD gọi InitMPSetupScreen
//  của ExWE.dll đúng 1 lần (dùng chung cho chơi đơn và chơi mạng). Mod móc vào ô import đó; sau đó người
//  chơi vẫn chỉnh tay được trong bảng cài đặt.
//  game+0x8fc (byte) = chơi màn dựng sẵn; game+0x97e (byte) = chơi mạng; game+0xae5 (byte) = Death Match
typedef void (WINAPI *ExInit_t)(void);
static ExInit_t o_ExInit;

static void set_d3kt_room(void)
{
    int ok = 1; uint32_t game = rd32(ADDR_GAME, &ok);
    uint8_t scen = 1, mp = 1, dm = 1;
    if (!g_d3kt || !ok || !game || !rd(game + 0x8fc, &scen, 1) || !rd(game + 0x97e, &mp, 1) || !rd(game + 0xae5, &dm, 1)) return;
    if (mp || scen || dm) return;
    *(volatile uint32_t *)(game + 0xa80) = 7;   // bản đồ: Hill Country
    *(volatile uint32_t *)(game + 0xa8c) = 1;   // điều kiện thắng: 0 Standard, 1 Conquest, 7 Time Limit, 8 Score
    *(volatile uint32_t *)(game + 0xadc) = 0;   // tài nguyên: 0 Default, 1 Medium, 2 High
    *(volatile uint32_t *)(game + 0xae0) = 0;   // đời bắt đầu: 0 Default
    *(volatile uint8_t *)(game + 0x985) = 0;    // lộ bản đồ
    *(volatile uint8_t *)(game + 0xad9) = 0;    // full công nghệ
}
// Giới hạn dân: chơi mạng đọc game+0xae6, còn offline hàm 0x507b70 trả số viết cứng 250 (0x507b84: mov al,0xfa; pop esi; ret).
// Vá chỗ đó nhảy sang đây: trận offline theo D3KT thì 200, còn lại vẫn 250.
#define ADDR_SP_POP 0x507b84
static int WINAPI sp_pop_cap(uint8_t *game)
{
    uint8_t scen = 1, dm = 1; uint32_t camp = 1;   // +0x9a0 = chiến dịch
    if (!g_d3kt || !rd((uintptr_t)game + 0x8fc, &scen, 1) || !rd((uintptr_t)game + 0xae5, &dm, 1) || !rd((uintptr_t)game + 0x9a0, &camp, 4)) return 250;
    return scen || dm || camp ? 250 : 200;
}
static int (WINAPI *const volatile g_spPop)(uint8_t *) = sp_pop_cap;
__attribute__((naked)) static void sp_pop_stub(void) // esi = game; trả về al
{
    __asm__ volatile("pushl %%esi\n\tcall *%0\n\tpopl %%esi\n\tret" ::"m"(g_spPop));
}
static int patch_sp_pop(void)
{
    static const uint8_t ORIG[] = {0xb0, 0xfa, 0x5e, 0xc3, 0x90};
    uint8_t cur[5], jmp[5] = {0xe9}; DWORD old;
    if (!rd(ADDR_SP_POP, cur, 5) || memcmp(cur, ORIG, 5)) return 0; // KHÔNG phải bản HD đã biết
    int32_t rel = (int32_t)((uintptr_t)sp_pop_stub - (ADDR_SP_POP + 5));
    memcpy(jmp + 1, &rel, 4);
    if (!VirtualProtect((void *)ADDR_SP_POP, 5, PAGE_EXECUTE_READWRITE, &old)) return 0;
    memcpy((void *)ADDR_SP_POP, jmp, 5);
    VirtualProtect((void *)ADDR_SP_POP, 5, old, &old);
    FlushInstructionCache(GetCurrentProcess(), (void *)ADDR_SP_POP, 5);
    return 1;
}
static void WINAPI h_ExInit(void) { o_ExInit(); set_d3kt_room(); }

static int hook_setup(void)
{
    HMODULE ex = GetModuleHandleW(L"ExWE.dll");
    void *fn = ex ? (void *)GetProcAddress(ex, "InitMPSetupScreen") : NULL;
    uint8_t *base = (uint8_t *)GetModuleHandleW(NULL);
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(base + ((IMAGE_DOS_HEADER *)base)->e_lfanew);
    IMAGE_DATA_DIRECTORY dir = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if (!fn || !dir.VirtualAddress) return 0;
    for (IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(base + dir.VirtualAddress); d->Name; d++) {
        if (_stricmp((char *)base + d->Name, "ExWE.dll")) continue;
        // các ô này KHÔNG có bảng tên riêng (OriginalFirstThunk = FirstThunk) nên so theo địa chỉ hàm
        for (void **s = (void **)(base + d->FirstThunk); *s; s++)
            if (*s == fn) { o_ExInit = (ExInit_t)fn; patch(s, h_ExInit); return 1; }
    }
    return 0; // KHÔNG phải bản HD đã biết: KHÔNG đụng vào
}

/* ====================================================================== */
/*  7. Phím tắt F6–F9 (game KHÔNG dùng các phím này khi bấm đơn)           */
/* ====================================================================== */
//  F7 ẩn/hiện · F8 xem dân tộc kế · Shift+F8 dân tộc trước · F6 về dân của bạn · F9 đổi góc
static void request_redraw(void)
{
    InterlockedExchange(&g_dirty, 1);
    EnterCriticalSection(&g_cs);
    if (g_primary && !g_busy) { remove_overlay(); draw_overlay(); }
    LeaveCriticalSection(&g_cs);
}

static int next_civ_id(int from, int dir)
{
    if (!g_ncivs) return 0;
    int idx = -1;
    for (int i = 0; i < g_ncivs; i++) if (g_civs[i].id == from) idx = i;
    if (idx < 0) idx = dir > 0 ? -1 : 0;
    idx = (idx + dir + g_ncivs) % g_ncivs;
    return g_civs[idx].id;
}

/* Tự bật F4 và F11 của game khi vào trận (theo mã xử lý phím của Game Screen):
   F4 : byte [[panel+0x5b4]+0x11c], khác 0 = đang bật
   F11: dword [[panel+0x514]+0x100], khác 0 = đang bật */
static int key_state(uint32_t panel, UINT vk) // -1 nếu KHÔNG đọc được
{
    int ok = 1;
    uint32_t o = rd32(panel + (vk == VK_F4 ? 0x5b4 : 0x514), &ok);
    if (!ok || !o) return -1;
    if (vk == VK_F4) { uint8_t b; return rd(o + 0x11c, &b, 1) ? b : -1; }
    uint32_t v = rd32(o + 0x100, &ok);
    return ok ? (int)v : -1;
}
static BOOL CALLBACK find_game_wnd(HWND h, LPARAM lp)
{
    DWORD pid = 0;
    GetWindowThreadProcessId(h, &pid);
    if (pid == GetCurrentProcessId() && IsWindowVisible(h) && !GetWindow(h, GW_OWNER)) { *(HWND *)lp = h; return FALSE; }
    return TRUE;
}
static void press_key(UINT vk)
{
    HWND h = NULL;
    EnumWindows(find_game_wnd, (LPARAM)&h);
    if (!h) return;
    UINT sc = MapVirtualKeyW(vk, 0);
    PostMessageW(h, WM_KEYDOWN, vk, 1 | (sc << 16));
    PostMessageW(h, WM_KEYUP, vk, 1 | (sc << 16) | 0xC0000000u);
}

static DWORD WINAPI key_thread(void *arg)
{
    (void)arg;
    uint32_t f11Panel = 0; DWORD f11Since = 0; int f11Tries = 0, f4Tries = 0;
    DWORD lastCheck = 0, matchStart = GetTickCount(), leftAt = 0;
    ULONGLONG stIni = 0, stTips = 0;
    int prev[4] = {0};
    unsigned sig = 0; DWORD lastSig = 0;
    int lastInMatch = -1;
    for (;;) {
        Sleep(30);
        int im = in_match();
        rec_tick(im);
        // tự nạp lại khi aoe_tips.ini hoặc file tips bị sửa (bộ cài / Notepad), KHÔNG cần mở lại game
        if (GetTickCount() - lastCheck > 1000u) {
            lastCheck = GetTickCount();
            ULONGLONG si = file_stamp(L"aoe_tips.ini"), st = 0;
            for (int i = 0; i < 12; i++) st = st * 31 + file_stamp(LEVEL_FILE[i / 6][i / 3 % 2][i % 3]);
            for (int i = 0; i < 4; i++) st = st * 31 + file_stamp(FOE_FILE[i / 2][i % 2]);
            if (si != stIni || st != stTips) {
                if (stIni || stTips) {
                    EnterCriticalSection(&g_cs);
                    load_cfg(); load_tips();
                    LeaveCriticalSection(&g_cs);
                    apply_game_patches();
                    logf_("nap lai cau hinh: level=%d font=%d '%ls'", g_level, g_font, g_fontName);
                    request_redraw();
                }
                stIni = si; stTips = st;
            }
        }
        if (im != lastInMatch) { // vào/ra trận: vẽ lại hoặc gỡ overlay
            lastInMatch = im;
            if (im) g_manual = 0;
            if (im && GetTickCount() - leftAt > 5000u) { matchStart = GetTickCount(); g_hiddenThisMatch = 0; } // trận mới
            if (!im) leftAt = GetTickCount();
            {
                int ok = 1; uint32_t panel = rd32(ADDR_CUR_PANEL, &ok), vt = ok && panel ? rd32(panel, &ok) : 0;
                uint32_t nm = panel ? rd32(panel + 0x1c, &ok) : 0; char name[32] = {0};
                if (nm) rd(nm, name, 31);
                logf_("in_match=%d panel=%08x vt=%08x name='%s' civ=%d map=%d water=%d", im, panel, vt, name, my_civ(),
                      map_type(), is_water_map(map_type()));
            }
            request_redraw();
        }
        if (im && g_autoHideMin && !g_hiddenThisMatch && GetTickCount() - matchStart > (DWORD)g_autoHideMin * 60000u) {
            g_hiddenThisMatch = 1; logf_("tu an sau %d phut", g_autoHideMin); request_redraw();
        }
        if (g_levelFlash && GetTickCount() >= g_levelFlash) { g_levelFlash = 0; request_redraw(); }
        if (im) {
            int ok = 1; uint32_t panel = rd32(ADDR_CUR_PANEL, &ok);
            if (ok && panel && panel != f11Panel) { f11Panel = panel; f11Since = GetTickCount(); f11Tries = 0; f4Tries = 0; }
            // đợi trận ổn định 1.5s rồi bật; thử tối đa 3 lần, mỗi lần cách 1s.
            // Chỉ làm ngay đầu trận, nên nếu bạn tự tắt thì mod KHÔNG bật lại.
            const UINT vks[2] = {VK_F4, VK_F11};
            int *tries[2] = {&f4Tries, &f11Tries};
            int en[2] = {g_autoF4, g_autoF11};
            for (int k = 0; k < 2; k++) {
                int *t = tries[k];
                if (!en[k] || *t >= 3 || GetTickCount() - f11Since <= 1500u + 1000u * *t) continue;
                int st = key_state(panel, vks[k]);
                if (st == 0) { press_key(vks[k]); (*t)++; logf_("auto F%d (lan %d)", k ? 11 : 4, *t); }
                else { if (*t) logf_("F%d dang bat (state=%d)", k ? 11 : 4, st); *t = 3; }
            }
        }
        // nội dung động (đời, đồng hồ, nâng cấp đã làm, đối thủ, bản đồ) đổi thì vẽ lại, kiểm tra 4 lần/giây
        if (im && g_visible && GetTickCount() - lastSig > 250u) {
            lastSig = GetTickCount();
            unsigned h = 2166136261u;
#define MIX(v) (h = (h ^ (unsigned)(v)) * 16777619u)
            MIX(cur_age()); MIX(g_mapTips ? is_water_map(map_type()) : 0);
            if (g_stats && g_statsOverlay) {
                MIX(g_rec.finished * 8 + g_rec.result); MIX(g_rec.ageAt[2] + g_rec.ageAt[3] * 7 + g_rec.ageAt[4] * 13);
            }
            if (g_hideDone) for (size_t u = 0; u < sizeof UPG / sizeof UPG[0]; u++) MIX(tech_done(UPG[u].id));
            if (g_enemyInfo) { Enemy e[8]; int ne = enemies(e, 8); MIX(ne); for (int q = 0; q < ne; q++) MIX(e[q].civ); }
#undef MIX
            if (h != sig) { sig = h; request_redraw(); }
        }
        DWORD pid = 0;
        GetWindowThreadProcessId(GetForegroundWindow(), &pid);
        int active = im && pid == GetCurrentProcessId();
        int ctrl = GetAsyncKeyState(VK_CONTROL) & 0x8000, alt = GetAsyncKeyState(VK_MENU) & 0x8000;
        int shift = GetAsyncKeyState(VK_SHIFT) & 0x8000;
        for (int i = 0; i < 4; i++) {
            int keys[4] = {g_keyHome, g_keyToggle, g_keyCiv, g_keyCorner};
            int down = active && !ctrl && !alt && (GetAsyncKeyState(keys[i]) & 0x8000);
            if (down && !prev[i]) {
                EnterCriticalSection(&g_cs);
                switch (i) {
                case 1: // ẩn/hiện
                    if (g_hiddenThisMatch) { g_hiddenThisMatch = 0; g_visible = 1; } // hiện lại sau khi tự ẩn
                    else g_visible = !g_visible;
                    break;
                case 2: g_visible = 1; g_manual = next_civ_id(g_manual ? g_manual : g_shownCiv, shift ? -1 : 1); break;
                case 0: g_visible = 1; g_manual = 0; break;
                case 3:
                    if (shift) { g_level = (g_level + 1) % 3; g_visible = 1; load_tips(); g_levelFlash = GetTickCount() + 3000; } // Shift+F9: đổi cấp độ
                    else g_corner = (g_corner + 1) & 3;
                    break;
                }
                save_cfg();
                stIni = file_stamp(L"aoe_tips.ini"); // tự ghi thì KHÔNG cần nạp lại
                LeaveCriticalSection(&g_cs);
                request_redraw();
            }
            prev[i] = down;
        }
    }
    return 0;
}

/* ====================================================================== */
BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID r)
{
    (void)r;
    if (reason == DLL_PROCESS_ATTACH) {
        g_self = h;
        DisableThreadLibraryCalls(h);
        GetModuleFileNameW(h, g_dataDir, MAX_PATH);
        wchar_t *s = wcsrchr(g_dataDir, L'\\'); if (s) *s = 0;
        GetModuleFileNameW(NULL, g_gameDir, MAX_PATH);
        s = wcsrchr(g_gameDir, L'\\'); if (s) *s = 0;
        InitializeCriticalSection(&g_cs);
        load_cfg();
        load_tips();
        apply_game_patches();
        int ok = hook_iat();
        logf_("tu dat tran offline theo D3KT: %s", hook_setup() ? "OK" : "bo qua (khong phai ban HD da biet)");
        logf_("gioi han dan offline 200 (D3KT): %s", patch_sp_pop() ? "OK" : "bo qua");
        logf_("AoE Tips mod v1.5.3 loaded; hook DirectDrawCreate: %s; %d civs", ok ? "OK" : "FAIL", g_ncivs);
        CloseHandle(CreateThread(NULL, 0, key_thread, NULL, 0, NULL));
    }
    return TRUE;
}
