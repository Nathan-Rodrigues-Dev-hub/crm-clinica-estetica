import { useState, type FormEvent } from 'react'
import { useLocation, useNavigate, Navigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'
import { mensagemErro } from '../api/client'
import { Field } from '../components/ui'
import { MARCA_MONOGRAMA } from '../lib/marca'
import { CONTAS_DEMO, SENHA_DEMO, ehDemo, mostrarContasDemo } from '../lib/ambiente'

export function LoginPage() {
  const { usuario, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const toast = useToast()

  // Credenciais pré-preenchidas só na demo/dev — em produção a tela nunca sugere conta nenhuma.
  const [email, setEmail] = useState(mostrarContasDemo ? CONTAS_DEMO[0].email : '')
  const [senha, setSenha] = useState(mostrarContasDemo ? SENHA_DEMO : '')
  const [enviando, setEnviando] = useState(false)

  if (usuario) return <Navigate to="/" replace />

  const destino = (location.state as { from?: { pathname: string } } | null)?.from?.pathname ?? '/'

  const entrar = async (emailLogin: string, senhaLogin: string) => {
    setEnviando(true)
    try {
      await login(emailLogin.trim(), senhaLogin)
      toast.sucesso('Bem-vindo(a)!')
      navigate(destino, { replace: true })
    } catch (err) {
      toast.erro(mensagemErro(err, 'Não foi possível entrar.'))
    } finally {
      setEnviando(false)
    }
  }

  const submeter = (e: FormEvent) => {
    e.preventDefault()
    void entrar(email, senha)
  }

  return (
    <div className="login-wrap">
      <div className="login-hero">
        <span className="hero-mark">{MARCA_MONOGRAMA}</span>
        <h2>Gestão completa da sua clínica de estética</h2>
        <p>Pacientes, anamnese online, triagem, agenda e prontuário — tudo em um só lugar, com segurança e LGPD.</p>
        <ul>
          <li>Anamnese por link, sem fricção para a paciente</li>
          <li>Triagem com decisão de agendar ou recusar</li>
          <li>Agenda por profissional, sem colisões</li>
        </ul>
      </div>

      <div className="login-panel">
        <form className="login-card" onSubmit={submeter}>
          <h1>Entrar</h1>
          <p className="muted" style={{ marginBottom: 22 }}>Acesse com suas credenciais.</p>

          <Field label="E-mail">
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoFocus />
          </Field>
          <Field label="Senha">
            <input type="password" value={senha} onChange={(e) => setSenha(e.target.value)} required />
          </Field>

          <button className="btn btn-primary btn-block" disabled={enviando} style={{ marginTop: 6 }}>
            {enviando ? 'Entrando…' : 'Entrar'}
          </button>

          {mostrarContasDemo && (
            <div className="login-seed">
              <strong>{ehDemo ? 'Ambiente de demonstração — dados fictícios.' : 'Contas de desenvolvimento.'}</strong>{' '}
              Entre com um clique como:
              <div className="login-demo-contas">
                {CONTAS_DEMO.map((c) => (
                  <button
                    key={c.email}
                    type="button"
                    className="btn btn-ghost login-demo-conta"
                    disabled={enviando}
                    onClick={() => void entrar(c.email, SENHA_DEMO)}
                  >
                    <strong>{c.papel}</strong>
                    <small>{c.descricao}</small>
                  </button>
                ))}
              </div>
            </div>
          )}
        </form>
      </div>
    </div>
  )
}
