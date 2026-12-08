# Pax et Bonum

Versione 1.0.0

Programma per Windows per pregare in suffragio delle Anime Sante del Purgatorio: 90 numeri, ciascuno con la sua intenzione.

«Pax et Bonum», Pace e bene, è il saluto caro alla tradizione francescana. Il suffragio per i defunti trova luce nella Sacra Scrittura [Cf. 2 Maccabei 12, 43-45].

*Fate del bene e pregate*

## Funzionalità

- 90 intenzioni di suffragio, estratte a sorte o scelte dalla griglia
- Lettura vocale delle intenzioni
- Suffragio automatico, con pause per le preghiere scelte
- Santo Rosario con i Misteri del giorno, testo che segue la voce, corona e illustrazioni
- Esportazione in PDF
- Scaling dell'interfaccia, scorciatoie da tastiera e guida con F1

## Requisiti

- Windows (applicazione Windows Forms)
- .NET 10 Desktop Runtime (SDK .NET 10 per compilare)
- Una voce italiana di sintesi vocale installata in Windows
- Microsoft Edge WebView2 Runtime per la guida in linea (se manca, la guida si apre nel browser predefinito)

## Compilazione

1. Apri `paxetbonum_v1.csproj` in Visual Studio.
2. Ripristina i pacchetti NuGet.
3. Compila ed esegui.

Accanto all'eseguibile servono:

```text
purgatoriopax.ico
Risorse\
  Guida.html
  purgatorio.png
  img\    estrai.png, estratti.png, impostazioni.png, rosario.png
  Font\   ETBook-Regular.ttf, ETBook-Bold.ttf, ETBook-Italic.ttf, ETBook-LICENSE.txt
          Cardo-Regular.ttf, Cardo-Bold.ttf, Cardo-Italic.ttf, OFL.txt
```

## Scorciatoie da tastiera

| Tasti | Azione |
|---|---|
| `F1` | Guida |
| `Ctrl`+`E` | Estrai un numero |
| `Ctrl`+`M` | Impostazioni |
| `Ctrl`+`S` o `Spazio` | Suffraga o ferma |
| `Ctrl`+`R` | Avvia, mette in pausa o riprende il Rosario (durante il Rosario anche `Spazio`) |
| `Ctrl`+`T` | Ferma il Rosario |
| `Ctrl`+`P` | Esporta in PDF sul Desktop |
| `Ctrl`+`A` | Azzera le estrazioni, dopo una conferma |

## English

Pax et Bonum is a Windows program to pray for the Holy Souls in Purgatory. The interface and the prayers are in Italian.

- 90 prayer intentions, drawn at random or picked from the grid
- Spoken reading of the intentions
- Automatic suffrage, with pauses for the selected prayers
- Holy Rosary with the Mysteries of the day, text following the voice, rosary beads and pictures
- PDF export
- Interface scaling, keyboard shortcuts and F1 help

## Licenza

Il codice sorgente è distribuito con licenza MIT: vedi [LICENSE](LICENSE).

Immagini e icone del programma sono state create con strumenti di intelligenza artificiale e non fanno parte del codice sorgente rilasciato sotto licenza MIT, salvo diversa indicazione.

Font e librerie di terze parti restano soggetti alle rispettive licenze: vedi [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Contatti

DisabiliCristiani: <disabilicristiani@gmail.com>
