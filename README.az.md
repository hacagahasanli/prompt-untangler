# Prompt Untangler

[English](README.md) · **Azərbaycanca**

[![Qarışıq mətn kopyalanır, Prompt Untangler onu aydın prompta çevirir](docs/demo.gif)](https://hacagahasanli.github.io/prompt-untangler/)

Kopyaladığın qarışıq mətni master prompt-a çevirən Mac və Windows app-ı.

1. Promptu kopyala (⌘C).
2. ⌃⌥D (Control + Option + D) bas.
3. ⌘V ilə yapışdır.

## Quraşdırma

### Mac

macOS 13+, Xcode Command Line Tools və giriş edilmiş [Claude Code](https://code.claude.com/docs/en/setup) lazımdır.

```bash
git clone https://github.com/hacagahasanli/prompt-untangler.git
cd prompt-untangler
./build.sh
open ~/Applications/PromptUntangler.app
```

### Windows

Windows 10 və ya 11 (64-bit) və giriş edilmiş Claude Code lazımdır. [PromptUntangler.exe](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler.exe) faylını yüklə və aç. Fayl imzalı deyil, ona görə Windows xəbərdarlıq edə bilər: **More info**, sonra **Run anyway** seç. İkon saatın yanında, bəzən **^** oxunun arxasında olur.

Qısayollar: **Ctrl+C**, **Ctrl+Alt+D**, **Ctrl+V**.

## Kateqoriya

Hansı sahədə işlədiyini seç, prompt həmin sahənin dilində yazılsın: *General* (hər mövzu), *Gaming*, *Development*, *Copywriting*. Qaralama başqa mövzudadırsa, həmişəki kimi yazılır.

- **Daimi seçim:** ikon → *My category*. ⌃⌥D həmişə onu işlədir.
- **Yalnız bir prompt üçün:** ⌃⌥G (Gaming), ⌃⌥B (Development), ⌃⌥W (Copywriting). Windows-da Ctrl+Alt+G, B, W.
- **Zolaqda:** kateqoriyanın adına bas, başqasını seç. Seçim qalır, əldəki prompt da həmin sahə üçün yenidən yazılır.

## Güc

Zolaqda kateqoriyanın adına bas və slider-i sürüşdür. Standart seçim *Fix*-dir.

- **Fix:** sözlərini aydınlaşdırır, istəmədiyin heç nə əlavə etmir.
- **Boost:** öz ideyanı tam gücü ilə yazır. Ümumi sözlər dəqiq səhnəyə çevrilir, ideyadakı boşluqlar dolur.
- **Invent:** bunların üstünə bir əsas ideya və bir neçə kiçik ideya əlavə edir. Kiçik ideyalar ayrıca siyahıdadır, bəyənmədiyini silirsən.

**Gaming**-də *Boost* və *Invent* görüntünü də qurur. "Real görünsün" AI-a heç nə demir, ona görə prompt bir əsas kadr təsvir edir və onu quran texnikaları nəticəsi ilə birlikdə yazır: "*normal map* təkər izini qara bassın", "*planar reflection* gölü güzgüyə çevirsin". Forma, səth, işıq, su, effekt, kamera, animasiya, zərbə, səs və interfeys daxildir.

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
