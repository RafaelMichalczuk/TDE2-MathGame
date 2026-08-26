namespace MathGame
{
    public partial class MainPage : ContentPage
    {
        int iLB1 = 0;
        int iLB3 = 0;
        string opAtual = "";

        float fR = 0.0f;
        int iAcertouCount = 0;
        int iErrouCount = 0;
        int totalPontos = 0;
        int questaoAtual = 0;
        const int TOTAL_QUESTOES = 10;

        int tempoRestante = 30;
        bool timerAtivo = false;
        System.Timers.Timer timer = null!;

        Random rand = new Random();

        public MainPage()
        {
            InitializeComponent();
            ConfigurarTimer();
            AtualizarPlacarTelaInicial();
        }

        private void AtualizarPlacarTelaInicial()
        {
            int recorde = Preferences.Default.Get("RecordePontos", 0);
            int partidas = Preferences.Default.Get("TotalPartidas", 0);

            lbRecorde.Text = $"Recorde: {recorde} pts";
            lbPartidasJogadas.Text = $"Partidas: {partidas}";
        }

        private void ConfigurarTimer()
        {
            timer = new System.Timers.Timer(1000);
            timer.Elapsed += (s, e) =>
            {
                if (!timerAtivo) return;

                tempoRestante--;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    lbTimer.Text = $"Tempo: {tempoRestante}s";

                    if (tempoRestante > 15)
                        lbTimer.TextColor = Colors.Green;
                    else if (tempoRestante > 5)
                        lbTimer.TextColor = Colors.Orange;
                    else
                        lbTimer.TextColor = Colors.Red;

                    if (tempoRestante <= 0)
                        ProcessarResposta(tempoEsgotado: true);
                });
            };
        }

        private async void btIniciar_Clicked(object? sender, EventArgs e)
        {
            if (!chkSuma.IsChecked && !chkSub.IsChecked && !chkMult.IsChecked && !chkDiv.IsChecked)
            {
                await DisplayAlertAsync("Aviso", "Selecione ao menos uma operação para jogar!", "OK");
                return;
            }

            iAcertouCount = 0;
            iErrouCount = 0;
            totalPontos = 0;
            questaoAtual = 0;

            lbAcertou.Text = "Acertos: 0";
            lbErrou.Text = "Erros: 0";
            lbPontuacao.Text = "Pontos: 0";

            panelConfig.IsVisible = false;
            panelJogo.IsVisible = true;

            ProximaQuestao();
        }

        private void ProximaQuestao()
        {
            if (questaoAtual >= TOTAL_QUESTOES)
            {
                FinalizarJogo();
                return;
            }

            questaoAtual++;
            pbProgresso.Progress = (double)questaoAtual / TOTAL_QUESTOES;

            GerarJogo();

            tempoRestante = 30;
            lbTimer.Text = "Tempo: 30s";
            lbTimer.TextColor = Colors.Green;
            timerAtivo = true;
            timer.Start();
        }

        public void GerarJogo()
        {
            int maxNum = pkDificuldade.SelectedIndex switch
            {
                0 => 10,  // Fácil
                1 => 50,  // Médio
                2 => 100, // Difícil
                _ => 10
            };

            List<string> ops = new List<string>();
            if (chkSuma.IsChecked) ops.Add("+");
            if (chkSub.IsChecked) ops.Add("-");
            if (chkMult.IsChecked) ops.Add("*");
            if (chkDiv.IsChecked) ops.Add("÷");

            opAtual = ops[rand.Next(ops.Count)];

            if (opAtual == "÷")
            {
                iLB3 = rand.Next(1, maxNum / 2 + 1);
                int multiplicador = rand.Next(1, maxNum / iLB3 + 1);
                iLB1 = iLB3 * multiplicador;
                fR = iLB1 / iLB3;
            }
            else
            {
                iLB1 = rand.Next(1, maxNum + 1);
                iLB3 = rand.Next(1, maxNum + 1);

                switch (opAtual)
                {
                    case "+": fR = iLB1 + iLB3; break;
                    case "-": fR = iLB1 - iLB3; break;
                    case "*": fR = iLB1 * iLB3; break;
                }
            }

            lb1.Text = Convert.ToString(iLB1);
            lb2.Text = opAtual;
            lb3.Text = Convert.ToString(iLB3);
            txR.Text = "";
        }

        private void btOK_Clicked(object? sender, EventArgs e) => ProcessarResposta(tempoEsgotado: false);

        private async void ProcessarResposta(bool tempoEsgotado)
        {
            timerAtivo = false;
            timer.Stop();

            float fResult = 0.0f;

            if (!tempoEsgotado)
            {
                if (!float.TryParse(txR.Text, out fResult))
                {
                    await DisplayAlertAsync("ERRO", "Digite um número válido!", "OK");
                    timerAtivo = true;
                    timer.Start();
                    return;
                }
            }

            if (!tempoEsgotado && Math.Abs(fResult - fR) < 0.01)
            {
                iAcertouCount++;

                int pesoDificuldade = (pkDificuldade.SelectedIndex + 1) * 10;
                int bonusVelocidade = tempoRestante * 2;
                totalPontos += pesoDificuldade + bonusVelocidade;

                lbAcertou.Text = $"Acertos: {iAcertouCount}";
                lbPontuacao.Text = $"Pontos: {totalPontos}";
                imR.Source = "win.png";
            }
            else
            {
                iErrouCount++;
                lbErrou.Text = $"Erros: {iErrouCount}";
                imR.Source = "loose.png";
            }

            await Task.Delay(2000);
            imR.Source = "question.png";

            ProximaQuestao();
        }

        private async void FinalizarJogo()
        {
            timer.Stop();
            timerAtivo = false;

            // Salvar e atualizar o placar
            int recordeAtual = Preferences.Default.Get("RecordePontos", 0);
            int partidasAtuais = Preferences.Default.Get("TotalPartidas", 0) + 1;
            bool novoRecorde = totalPontos > recordeAtual;

            if (novoRecorde)
            {
                Preferences.Default.Set("RecordePontos", totalPontos);
            }
            Preferences.Default.Set("TotalPartidas", partidasAtuais);

            AtualizarPlacarTelaInicial();

            string mensagemRecorde = novoRecorde ? "\n🎉 NOVO RECORDE ALCANÇADO!" : "";

            string classificacao = totalPontos switch
            {
                >= 800 => "Lendário! 🏆",
                >= 500 => "Excelente! 🌟",
                >= 300 => "Bom Trabalho! 👍",
                _ => "Precisa Treinar Mais! 📚"
            };

            await DisplayAlertAsync("Fim de Jogo!",
                $"Partida Concluída!\n\n" +
                $"Pontuação Total: {totalPontos}{mensagemRecorde}\n" +
                $"Acertos: {iAcertouCount}/{TOTAL_QUESTOES}\n" +
                $"Erros: {iErrouCount}/{TOTAL_QUESTOES}\n" +
                $"Desempenho: {classificacao}", "OK");

            panelJogo.IsVisible = false;
            panelConfig.IsVisible = true;
        }
    }
}