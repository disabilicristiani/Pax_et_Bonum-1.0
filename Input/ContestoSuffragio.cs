using System.Windows.Forms;

namespace Input
{
    // Gestisce il "ricambio" delle finestre principali dell'applicazione.
    //
    // Application.Run(Form) legherebbe la chiusura di QUELLA form precisa
    // alla terminazione dell'intera applicazione (chiudi la finestra →
    // l'app posta un WM_QUIT e termina). Va benissimo se la form
    // principale resta sempre la stessa per tutta la vita del programma,
    // ma qui vogliamo poter chiudere davvero FormESTRAI, aprire
    // FormESTRATTI massimizzata e, alla sua chiusura, riaprire una
    // FormESTRAI nuova di zecca — e ripetere il ciclo tutte le volte
    // che serve.
    //
    // La soluzione corretta è un ApplicationContext personalizzato: la
    // sua proprietà MainForm può essere riassegnata in corsa. Ogni volta
    // che viene riassegnata, l'ApplicationContext smette di "ascoltare"
    // la chiusura della vecchia finestra e inizia ad ascoltare quella
    // nuova. Così l'app termina solo quando si chiude la finestra
    // ATTUALMENTE assegnata a MainForm, e possiamo chiudere/riaprire le
    // altre liberamente senza terminare il programma per sbaglio.
    public sealed class ContestoSuffragio : ApplicationContext
    {
        public ContestoSuffragio()
        {
            MostraNuovaFormEstrai();
        }

        internal void MostraNuovaFormEstrai()
        {
            var form = new FormESTRAI(this);
            MainForm = form;
            form.Show();
        }

        // Chiamato da FormESTRAI quando l'utente estrae un numero: mostra
        // FormESTRATTI già massimizzata e chiude davvero la FormESTRAI
        // corrente. Quando FormESTRATTI verrà chiusa, riapre una nuova
        // FormESTRAI automaticamente.
        internal void MostraFormEstrattiEChiudiEstrai(FormESTRAI formEstraiCorrente, int numeroEstratto)
        {
            var formEstratti = new Listbox.FormESTRATTI(numeroEstratto);

            formEstratti.FormClosed += (s, e) => MostraNuovaFormEstrai();

            // Da qui in poi è FormESTRATTI la finestra "principale":
            // chiudere formEstraiCorrente non farà più terminare l'app.
            MainForm = formEstratti;

            // IMPORTANTE: WindowState va impostato DOPO Show(), non prima.
            // Se lo si imposta nell'object initializer (cioè prima che la
            // finestra abbia un handle Win32), Windows non registra mai
            // correttamente le dimensioni "di ripristino": la finestra
            // appare grande quanto lo schermo ma il sistema operativo non
            // la considera davvero "massimizzata", e il pulsante nativo
            // massimizza/ripristina nella barra del titolo resta inerte
            // ai click. Mostrando prima la finestra in stato Normal e
            // massimizzandola subito dopo, Windows registra correttamente
            // lo stato di partenza e il pulsante funziona come atteso.
            formEstratti.Show();
            formEstratti.WindowState = FormWindowState.Maximized;

            formEstraiCorrente.Close();
        }
    }
}