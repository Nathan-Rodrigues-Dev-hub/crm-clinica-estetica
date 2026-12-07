# Pitch Confra 2026: Essenza (CRM para clínicas de estética)

Apresentação: Nathan Rodrigues

Deck de 5 slides (visão executiva): https://claude.ai/artifact/XwqrDN8hW2ETGvdNSFrJo7

Deck completo de 8 slides: https://claude.ai/artifact/58xKi1z1QzQWtXwSK8ejf1 (as falas também estão nas notas do apresentador de cada slide)

## Roteiro de 5 minutos (1 minuto por bloco)

| Tempo | Slide | Fala |
|---|---|---|
| 0:00 | Capa | "Toda clínica de estética recebe o interesse da cliente pelo WhatsApp e depois se perde em papel, print e planilha. Eu trouxe o Essenza, um CRM feito para clínica de estética, e que já está pronto." |
| 0:10 → 1:00 | **Produto** | A dor (WhatsApp + ficha em papel + dado de saúde sem LGPD). A solução: link de anamnese sem login → fila de triagem → agendar ou recusar com motivo. R$ 120 por profissional/mês. |
| (rápido) | Demo | Não é protótipo: sistema pronto, com testes automatizados, deploy com HTTPS e controle por papel (recepção não vê dado clínico). |
| 1:00 → 2:00 | **Cliente** | Brasil é o 3º mercado de estética do mundo. 236 mil negócios de beleza abertos em 2025 (+18,5%), ~14 mil como ME/EPP: clínica com equipe. Por que nós: anamnese + LGPD de saúde nativas, preço por vaga. |
| 2:00 → 3:00 | **Ida ao mercado** | Jan: vitrine nas redes (perfil no Instagram e TikTok, vídeo-demo, teste grátis na bio). Jan–Fev: multi-clínica (já especificado na issue #30). Mar: 5 primeiras vindas das redes, com 30 dias grátis. Abr–Dez: 2 a 3 clínicas/mês. |
| 3:00 → 4:00 | **Canais** | **Canal principal: redes sociais.** Reels de 30 s mostrando a paciente preenchendo a anamnese e a clínica agendando; link de teste grátis na bio; conteúdo sobre LGPD e anamnese digital; anúncio segmentado para donos de clínica e parceria com perfis de harmonização. Reforço: indicação (1 mês grátis), cursos e distribuidores (comissão), demo no WhatsApp para quem chega pelas redes. |
| 4:00 → 5:00 | **Retorno** | Ver tabela abaixo. "O investimento volta em 7 meses e o ano fecha com ~R$ 75 mil de lucro." |
| 4:50 | Pedido | "O produto existe e está pronto. Com R$ 20 mil e as redes sociais como vitrine, a gente chega a 30 clínicas no ano." |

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

> Premissas são minhas estimativas: ajuste horas de dev, verba de marketing e ritmo de vendas à sua realidade antes do dia 18.

## Concorrência (referência de preço)

- Trinks (agenda de salão): R$ 55 a R$ 146/mês no plano mensal, por faixa de equipe. Não faz anamnese nem trata dado de saúde.
- Sistemas para clínica (Clinicorp, Belle): não publicam preço; planos genéricos de clínica giram em R$ 300–500/mês para até 4 profissionais.
- Essenza com 4 profissionais = R$ 480/mês: mesma faixa, com anamnese + triagem + LGPD.

## Fontes

- Sebrae, abertura de negócios de beleza em 2025: https://agenciasebrae.com.br/cultura-empreendedora/a-cada-hora-27-negocios-de-beleza-sao-abertos-no-pais-crescimento-foi-de-185-em-2025/
- Mordor Intelligence via Paraíba Business (Brasil 3º mercado de estética): https://paraibabusiness.com.br/mercado-de-estetica-deve-atingir-us-416-bil
- Preços Trinks (via Hackceleration): https://hackceleration.com/pt/labs/melhor/agenda-online-para-salao-de-beleza

## Prints (sistema rodando localmente, dados fictícios, com a marca Essenza)

`prints/01-login.png` · `12-divulgacao.png` · `13-triagem-origem.png` · `14-agenda-lembrete.png` · `15-link-bio-celular.png` · `02-painel.png` · `03-triagem-fila.png` · `04-triagem-detalhe.png` · `05-agenda.png` · `06-pacientes.png` · `07-paciente-ficha.png` · `08-catalogo.png` · `09-equipe.png` · `10-anamnese-celular.png` · `11-anamnese-celular-completa.png`
