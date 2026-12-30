# Prompt Untangler

[English](README.md) · **Azərbaycanca**

[![Qarışıq mətn kopyalanır, Prompt Untangler onu aydın prompta çevirir](docs/demo.gif)](https://hacagahasanli.github.io/prompt-untangler/)

Kopyaladığın qarışıq mətni master prompt-a çevirən Mac və Windows app-ı.

1. Promptu kopyala (⌘C).
2. ⌃⌥D (Control + Option + D) bas.
3. ⌘V ilə yapışdır.

## Əvvəl və sonra

![Eyni istəkdən qurulan iki oyun: solda adi prompt, sağda düzəldilmiş prompt](docs/before-after.jpg)

![Düzəldilmiş promptun oyunu hərəkətdə: qaçış, iki əsgərin ölümü və oyunçunun öz ölümü](docs/battle.webp)

Hər iki oyunu Claude Opus 5.6 özü qurub, hər promptdan bir dəfə. Qaydaları məhz bu istək üzərində təkmilləşdirmişəm, ona görə bu, yaxşı haldır, orta nəticə deyil. [Tam promptlar və zəif yerlər](docs/examples.md#gaming-blueprint-with-both-games) (ingiliscə).

## Quraşdırma

Hər iki sistemdə quraşdırılmış və giriş edilmiş [Claude Code](https://code.claude.com/docs/en/setup) lazımdır.

### Mac

macOS 13+, Apple silicon və ya Intel.

1. [PromptUntangler-mac.zip](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler-mac.zip) faylını yüklə, aç və app-ı *Applications* qovluğuna at.
2. Aç. App Apple tərəfindən təsdiqlənməyib, ona görə macOS ilk dəfə onu bloklayır: **System Settings → Privacy & Security** bölməsində aşağı düş və **Open Anyway** seç.

Yüklənən fayla etibar etmək istəmirsənsə, özün qur (Xcode Command Line Tools lazımdır):

```bash
git clone https://github.com/hacagahasanli/prompt-untangler.git && cd prompt-untangler && ./build.sh && open ~/Applications/PromptUntangler.app
```

### Windows

Windows 10 və ya 11 (64-bit). [PromptUntangler.exe](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler.exe) faylını yüklə və aç. Fayl imzalı deyil, ona görə Windows xəbərdarlıq edə bilər: **More info**, sonra **Run anyway** seç. İkon saatın yanında, bəzən **^** oxunun arxasında olur.

Qısayollar: **Ctrl+C**, **Ctrl+Alt+D**, **Ctrl+V**.

### Claude Code plugin-i

Eyni qaydalar app-sız, Linux-da da işləyir:

```bash
claude plugin marketplace add hacagahasanli/prompt-untangler && claude plugin install prompt-untangler@prompt-untangler
```

Sonra `/untangle gaming boost qaralaman` yaz. Promptu göstərir və gözləyir.

## Kateqoriya

Seçməyə ehtiyac yoxdur: *Auto* qaralamanı oxuyur və kateqoriyanı özü seçir, zolaq da hansını seçdiyini göstərir. Bu, təxminən bir saniyə çəkir. Həmişə eyni sahədə işləyirsənsə, özün seçə bilərsən: *General* (hər mövzu), *Gaming*, *Autopilot* (oyunu tam AI-yə həvalə et), *Reels* (oyundan qısa video), *Development*, *Copywriting*. Qaralama başqa mövzudadırsa, həmişəki kimi yazılır.

- **Daimi seçim:** ikon → *My category*. ⌃⌥D həmişə onu işlədir.
- **Yalnız bir prompt üçün:** ⌃⌥G (Gaming), ⌃⌥A (Autopilot), ⌃⌥R (Reels), ⌃⌥B (Development), ⌃⌥W (Copywriting). Windows-da Ctrl+Alt+G, A, R, B, W.
- **Zolaqda:** kateqoriyanın adına bas, başqasını seç. Seçim qalır, əldəki prompt da həmin sahə üçün yenidən yazılır.

## Güc

Zolaqda kateqoriyanın adına bas və slider-i sürüşdür. Standart seçim *Fix*-dir.

- **Fix:** sözlərini aydınlaşdırır, istəmədiyin heç nə əlavə etmir.
- **Boost:** öz ideyanı tam gücü ilə yazır. Ümumi sözlər dəqiq səhnəyə çevrilir, ideyadakı boşluqlar dolur.
- **Invent:** bunların üstünə bir əsas ideya və bir neçə kiçik ideya əlavə edir. Kiçik ideyalar ayrıca siyahıdadır, bəyənmədiyini silirsən.
- **Blueprint:** "CS:GO kimi oyun" yazırsan, prompt onu hissələrə ayırır və hər hissəni öz adı ilə istəyir: necə dayanırsan, güllələr necə qalxır, botlar nəyi bilə bilər. [Real nümunə](docs/examples.md#gaming-blueprint).

**Gaming**-də *Boost* və *Invent* görüntünü də qurur. "Real görünsün" AI-a heç nə demir, ona görə prompt bir əsas kadr təsvir edir və onu quran texnikaları nəticəsi ilə birlikdə yazır: "*normal map* təkər izini qara bassın", "*planar reflection* gölü güzgüyə çevirsin". Forma, səth, işıq, su, effekt, kamera, animasiya, zərbə, səs və interfeys daxildir.

**Autopilot** oyunu AI-yə həvalə edir: prompt ona qərar vermək haqqını, oyunda görünən meyarı və "oyna, ən zəif yeri düzəlt, yenidən oyna" dövrəsini verir. Yayımlamaq, pul xərcləmək və bərpası olmayan silmə səndə qalır. İş daha uzun çəkir və Claude limitindən daha çox gedir.

**Reels** oyundan Reels, Shorts və TikTok videosu üçündür. Hekayəni uydurmur, Claude-a onu oyunun özündən tapdırır: ilk kadr, nəyin gözlənildiyi, zərbənin yeri, sonluq. Əlindəki yazıdan klip kəsmək, AI video üçün kadr, ssenari və mağaza şəkilləri üçün də işləyir.

**Development**-də səhifə və ekran qaralamaları dizayner gözü ilə yazılır: birinci ekran bir cümlə ilə, sonra şrift, rəng, düzülüş və hərəkət.

Seçim bütün kateqoriyalar üçün qalır, əldəki prompt da yenidən yazılır. Menyuda *Strength* adı ilə də var. Qısa suallar hər gücdə qısa qalır, bug-lara ideya əlavə olunmur.

## Pəncərə

Zolaq ekranın yuxarısında, ortada açılır və fokusu götürmür, ona görə altında işləməyə davam edə bilərsən. Səhifələr (Spaces), virtual masaüstülər və tam ekranlı app-lar arasında keçəndə də yerində qalır.

- **Mətnə və ya ⌄ düyməsinə klik**: tam mətni açır, yenidən klik yığır.
- **■ və ya ⌃⌥D**: dayandırır. Kopyaladığın mətn yerində qalır, ↻ yenidən başladır.
- **– düyməsi**: zolağı ən yuxarıdakı kiçik fiqura yığır, fiqura klik geri açır. Seçdiyin ölçü yadda qalır.
- **Kopyala düyməsi**: göstərilən mətni yenidən kopyalayır.

İnterfeys ingiliscədir, nəticə isə qaralamanın öz dilində gəlir. Menyuda: nəticənin dili, *Paste it for me when ready*, *Then send it (Enter)*, *Always keep at the top*, *Open at login*.

## Özü yapışdırsın

macOS bir dəfə Accessibility icazəsi istəyir. Terminalda yalnız Claude Code pəncərəsinə yapışdırır, köhnə qaralamanı Ctrl+U ilə təmizləyir (Ctrl+Y geri qaytarır). Bu arada nəsə yazmısansa və ya klik etmisənsə, yapışdırmır. App yenidən yığılanda icazəni təzədən vermək lazım olur.

## Məxfilik

- Yalnız ⌃⌥D basanda clipboard-u oxuyur. Sessiyaları oxumur, tarixçə saxlamır.
- Mətn Claude-a sənin Claude Code girişinlə gedir. Tanınan parol və token-lər göndərilmir, nəticədə yerinə qaytarılır.
- Parol menecerinin "gizli" işarələdiyi mətni oxumur.

## Promptları yaxşılaşdırmaq

Qaydalar `Sources/Rules.swift` faylındadır. Tənqidçi app-ın içində deyil, ayrıca alətdir: `python3 tools/critic.py "qaralaman"` nəticəni sərt tənqid edir və hansı qaydanın çatmadığını deyir. Dəyişəndən sonra app-dan çıx və `./build.sh` işlət.

Terminaldan: `pbpaste | ~/Applications/PromptUntangler.app/Contents/MacOS/PromptUntangler --fix`
