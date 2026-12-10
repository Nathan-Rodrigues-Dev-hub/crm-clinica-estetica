# Pitch Confra 2026: Essenza (CRM para clínicas de estética)

Apresentação: Nathan Rodrigues

Deck de 5 slides (visão executiva): https://claude.ai/artifact/XwqrDN8hW2ETGvdNSFrJo7

Deck completo de 8 slides: https://claude.ai/artifact/58xKi1z1QzQWtXwSK8ejf1 (as falas também estão nas notas do apresentador de cada slide)

## Ideia principal

**"O Essenza já existe: leva a cliente do Instagram à agenda, com a ficha de saúde dentro da LGPD. Com R$ 20 mil e as redes como vitrine, chega a 30 clínicas no ano e devolve o investimento em 7 meses."**

## Roteiro de 5 minutos (deck de 5 slides, 1 minuto cada)

| Tempo | Slide | Ideia do slide | Falas principais |
|---|---|---|---|
| 0:00 → 1:00 | **1 · Visão** | O que é e quanto vale | "Toda clínica recebe a cliente pelo Instagram e pelo WhatsApp e depois se perde em papel, print e planilha." · "O Essenza leva do link na bio até a agenda, sem papel." · "R$ 120 por profissional por mês; 30 clínicas no ano; investimento de volta em 7 meses." |
| 1:00 → 2:00 | **2 · Riscos** | A dor é real e o mercado é grande | "Hoje a clínica corre três riscos: cliente perdida no WhatsApp, ficha de saúde em papel sem LGPD e agenda à mão." · "O Brasil é o 2º país do mundo em procedimentos estéticos: 3,2 milhões por ano (ISAPS, set/2026)." · "Em 2025 abriram 236 mil negócios de beleza; uns 14 mil já são clínica com equipe: esse é o nosso cliente." |
| 2:00 → 3:00 | **3 · Pronto** | Não é ideia, está funcionando | "A cliente clica na bio, escolhe o procedimento e preenche a anamnese no celular, sem login." · "A clínica vê de onde veio cada cliente e decide agendar ou recusar com motivo." · "Vira horário sem choque e o lembrete sai no WhatsApp em um clique." · "A LGPD já está pronta: consentimento, registro de quem acessou e exclusão." |
| 3:00 → 4:00 | **4 · Mercado** | Como vende e como escala | "O canal são as redes, porque é lá que a dona de clínica vive: reels de 30 s, anúncio segmentado e parceria com perfis de harmonização." · "É assinatura: a clínica paga pelo uso, não instala nada; a Devex hospeda, como no S360." · "Cadastro sozinha e 30 dias grátis; cada ficha vai mostrar 'feito com Essenza': uma clínica traz a próxima." |
| 4:00 → 5:00 | **5 · Retorno** | O pedido e a conta | "O que vocês viram não entra na conta: os R$ 20 mil pagam o que falta." · "R$ 480 por clínica por mês, 30 clínicas, R$ 93,6 mil no primeiro ano." · **Fecho:** "O produto existe e está pronto. Com R$ 20 mil e as redes como vitrine, a gente chega a 30 clínicas no ano." |

**Se perguntarem "e os dados de 2026?":** o ano ainda não fechou; o consolidado sai em fevereiro de 2027. O dado de 2025 é o último ano fechado (Sebrae, fev/2026). Do ano corrente: a ISAPS publicou em setembro a pesquisa global (Brasil 2º do mundo, 3,2 milhões de procedimentos, 1º em cirurgias); o Sebrae projeta R$ 140 bilhões movimentados pelo setor de beleza em 2026; e a Clinicorp mediu +27,3% em procedimentos estéticos de janeiro a agosto de 2026 (é empresa de software para clínicas, então use como sinal, não como dado do setor). Cuidado: o +18,5% é abertura de empresas, não crescimento do setor; o Sebrae mostra estabelecimentos +1,2% e faturamento +11,2% de 2024 para 2025.

## Os números (slide "O retorno" do PDF da Confra)

| O que mostrar | Número |
|---|---|
| Investimento para lançar | R$ 20.000: R$ 8 mil multi-clínica (#30) · R$ 4 mil anamnese por procedimento (#54) · R$ 6 mil marketing nas redes sociais · R$ 2 mil contrato/LGPD. O que já está pronto (link na bio, triagem, agenda, lembrete, painel de origens, LGPD) não entra na conta |
| Preço de venda | R$ 120 por profissional/mês (ticket médio R$ 480 com 4 vagas) |
| Meta de clientes | 30 clínicas em 12 meses (2,5 novas/mês) |
| Receita prevista | R$ 93.600 no primeiro ano (R$ 14,4 mil/mês recorrente no mês 12) |
| Prazo de retorno | 7 meses |

**Conta:** receita do mês *m* = 1.200 × *m* (2,5 clínicas × R$ 480 × *m*). Custo operacional R$ 1.500/mês (servidor, anúncios contínuos, suporte).
Acumulado no mês 6 = 25.200 − 9.000 = R$ 16.200 (ainda não pagou). Mês 7 = 33.600 − 10.500 = **R$ 23.100 > R$ 20.000**.
Lucro do ano 1 = 93.600 − 18.000 = R$ 75.600.

## Modelo de venda e escala (para perguntas da banca)

- **É pagar pelo uso (SaaS), como o S360:** a documentação do S360 fala em "licenciamento de uso, Cloud/SaaS, versões e planos". A clínica não compra software, paga mensalidade; a Devex hospeda, atualiza e cuida da segurança.
- **Dois caminhos, mesmo código:** (1) Essenza como produto próprio para clínicas pequenas e médias que chegam pelas redes, com cadastro sozinha e assinatura mensal; (2) módulo dentro do S360 para redes e franquias que já usam ou vão usar o S360.
- **Separação por clínica:** o S360 já é multi-tenant, com um banco de dados por cliente. O que falta no Essenza é integrar ao login, tenant e empresa do S360 (#35/#37), não construir multi-tenant do zero. **O valor da linha "Multi-clínica" (R$ 8 mil) depende do Gustavo** e pode cair.
- **Cobrança pelo próprio S360:** contrato recorrente com faturamento mensal, boleto, Pix e link de pagamento (módulos de Contratos e Recebíveis).
- **Crescer sem aumentar a equipe:** cadastro sozinha, teste grátis, o link na bio como propaganda e parceiros do setor com comissão.
- **Ainda não existe:** o cadastro sozinha da clínica e o selo "feito com Essenza" no formulário são plano, não estão prontos.
- **Pendente de confirmar com a Devex:** faixa de preço dos planos do S360 e se dá para ter um plano "Essenza" separado.

## LGPD: o que já está pronto (para perguntas da banca)

- **Consentimento específico para dado de saúde (LGPD art. 11)** na ficha, com data e versão do termo; sem ele a ficha não é enviada. Política de privacidade em `/privacidade`.
- **Trilha de quem acessou:** abrir a anamnese (triagem ou ficha) e ver as fotos fica registrado com usuário e hora; o Admin vê em "Quem acessou".
- **Direitos da paciente:** "Exportar dados" (cópia completa) e "Anonimizar" (apaga nome, CPF, contato e fotos, com confirmação e motivo).
- **Acesso por papel:** a recepção não vê dado clínico. Fotos com consentimento clínico e público separados.
- **Infraestrutura, se rodar na Devex:** Azure Sul do Brasil, um banco por cliente, backup diário criptografado (AES-256), testes de invasão externos (doc "Privacidade e Segurança" do S360). Atenção: as cópias de backup são replicadas para os EUA, e a política precisa citar isso.
- **Ainda falta:** revisão jurídica da política e do contrato (a linha de R$ 2 mil).

> Premissas são minhas estimativas: ajuste horas de dev, verba de marketing e ritmo de vendas à sua realidade antes do dia 18.

## Concorrência (referência de preço)

- Trinks (agenda de salão): R$ 55 a R$ 146/mês no plano mensal, por faixa de equipe. Não faz anamnese nem trata dado de saúde.
- Sistemas para clínica (Clinicorp, Belle): não publicam preço; planos genéricos de clínica giram em R$ 300–500/mês para até 4 profissionais.
- Essenza com 4 profissionais = R$ 480/mês: mesma faixa, com anamnese + triagem + LGPD.

## Fontes

- Sebrae, abertura de negócios de beleza em 2025: https://agenciasebrae.com.br/cultura-empreendedora/a-cada-hora-27-negocios-de-beleza-sao-abertos-no-pais-crescimento-foi-de-185-em-2025/
- ISAPS, Global Survey 2025 (publicada em 29/09/2026; Brasil 2º do mundo, 3,2 milhões de procedimentos, 1º em cirurgias): https://www.isaps.org/discover/about-isaps/global-statistics/global-survey-2025-full-report-and-press-releases/
- Sebrae RN, Negócios de estética e beleza 2026 (R$ 140 bilhões em 2026): https://blog.rn.sebrae.com.br/negocios-estetica-beleza-2026-oportunidades-brasil/
- Comunidade Sebrae PR (estabelecimentos +1,2%, faturamento +11,2%): https://sebraepr.com.br/comunidade/artigo/o-crescimento-surpreendente-do-mercado-de-beleza-no-brasil
- Clinicorp via imprensa (+27,3% em procedimentos, jan–ago/2026; fonte de concorrente): https://portaldosfamosos.com.br/2026/09/01/faturamento-com-estetica-em-clinicas-odontologicas-cresce-366/
- Preços Trinks (via Hackceleration): https://hackceleration.com/pt/labs/melhor/agenda-online-para-salao-de-beleza

## Prints (sistema rodando localmente, dados fictícios, com a marca Essenza)

`prints/01-login.png` · `12-divulgacao.png` · `13-triagem-origem.png` · `14-agenda-lembrete.png` · `15-link-bio-celular.png` · `16-consentimento-lgpd.png` · `17-politica-privacidade.png` · `18-lgpd-paciente.png` · `19-anonimizar.png` · `02-painel.png` · `03-triagem-fila.png` · `04-triagem-detalhe.png` · `05-agenda.png` · `06-pacientes.png` · `07-paciente-ficha.png` · `08-catalogo.png` · `09-equipe.png` · `10-anamnese-celular.png` · `11-anamnese-celular-completa.png`
