/**
 * Política de privacidade exibida à paciente a partir da ficha de anamnese.
 * Texto-base (versão 2026-12, igual a TermoLgpd.VersaoAtual no backend): revisar com o jurídico
 * antes de vender para clínicas e sempre que mudar, trocando a versão nos dois lugares.
 */
export function PrivacidadePage() {
  return (
    <div className="intake">
      <div className="intake-container">
        <div className="card politica">
          <h1>Política de privacidade da ficha de anamnese</h1>
          <p className="muted">Versão 2026-12</p>

          <h2>Quem cuida dos seus dados</h2>
          <p>
            A clínica que enviou este link é a <strong>controladora</strong> dos seus dados: é ela quem decide como
            eles são usados. O sistema Essenza, usado pela clínica, atua como <strong>operador</strong>: guarda os dados
            em nome da clínica e não os usa para nenhuma outra finalidade.
          </p>

          <h2>Quais dados coletamos</h2>
          <ul>
            <li>Identificação e contato: nome, CPF, telefone, data de nascimento, sexo e endereço.</li>
            <li>Dados de saúde: peso, altura, respostas da anamnese (doenças, alergias, medicamentos, gestação etc.) e o motivo estético.</li>
            <li>Fotos de antes e depois, somente se você autorizar na clínica.</li>
            <li>Por qual canal você chegou (por exemplo, Instagram), para a clínica saber de onde vêm os atendimentos.</li>
          </ul>

          <h2>Para que usamos</h2>
          <ul>
            <li>Avaliar se o procedimento é indicado e seguro para você.</li>
            <li>Agendar, realizar e acompanhar o atendimento.</li>
            <li>Falar com você sobre o seu atendimento (por exemplo, lembrete no WhatsApp).</li>
          </ul>
          <p>
            Dados de saúde são <strong>dados sensíveis</strong> (LGPD, art. 11). Só os tratamos com o seu consentimento,
            dado na ficha, e para proteger a sua saúde no atendimento. Seus dados <strong>não são vendidos</strong> nem
            usados para publicidade de terceiros. Fotos só são usadas em divulgação se você autorizar isso separadamente.
          </p>

          <h2>Quem pode ver</h2>
          <p>
            Só a equipe da clínica, cada pessoa conforme a função: a recepção vê cadastro e agenda; os dados de saúde e as
            fotos ficam restritos aos profissionais e à administração. Todo acesso à sua ficha fica registrado
            (quem abriu e quando).
          </p>

          <h2>Segurança e por quanto tempo guardamos</h2>
          <p>
            Os dados trafegam criptografados (HTTPS) e ficam em ambiente com acesso restrito por login. Guardamos enquanto
            durar o seu atendimento e pelo prazo exigido pelas normas de guarda de prontuário; depois disso, ou a seu
            pedido quando a lei permitir, os dados são anonimizados.
          </p>

          <h2>Seus direitos</h2>
          <p>Você pode, a qualquer momento e sem custo, pedir à clínica:</p>
          <ul>
            <li>confirmação e acesso aos seus dados, inclusive uma cópia completa;</li>
            <li>correção de dados incompletos ou errados;</li>
            <li>exclusão ou anonimização;</li>
            <li>informação sobre com quem os dados foram compartilhados;</li>
            <li>revogação do consentimento.</li>
          </ul>
          <p>
            Para isso, fale diretamente com a clínica pelo mesmo canal em que recebeu este link. Se a resposta não
            resolver, você também pode procurar a ANPD (Autoridade Nacional de Proteção de Dados).
          </p>
        </div>
      </div>
    </div>
  )
}
