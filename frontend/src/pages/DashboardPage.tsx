import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { agendaApi, procedimentosApi, triagemApi } from '../api/services'
import { useAuth } from '../auth/AuthContext'
import { Card, PageHeader } from '../components/ui'
import { ArrowRight, Link2 } from 'lucide-react'
import { SeloAlertas } from '../components/Alertas'
import { GerarLinkModal } from '../components/GerarLinkModal'
import { Spinner } from '../components/Spinner'
import { formatarHora, rotuloStatus } from '../lib/format'
import type { AgendamentoDto, SolicitacaoListItem } from '../api/types'

export function DashboardPage() {
  const { usuario, temPapel } = useAuth()
  const [carregando, setCarregando] = useState(true)
  const [fila, setFila] = useState<SolicitacaoListItem[]>([])
  const [agendaHoje, setAgendaHoje] = useState<AgendamentoDto[]>([])
  const [procAtivos, setProcAtivos] = useState(0)
  const [modalLink, setModalLink] = useState(false)

  useEffect(() => {
    const hoje = new Date()
    const inicio = new Date(hoje.getFullYear(), hoje.getMonth(), hoje.getDate(), 0, 0, 0)
    const fim = new Date(hoje.getFullYear(), hoje.getMonth(), hoje.getDate(), 23, 59, 59)

    Promise.all([
      triagemApi.fila(),
      agendaApi.listar(undefined, inicio.toISOString(), fim.toISOString()),
      procedimentosApi.listar(false),
    ])
      .then(([f, a, p]) => {
        setFila(f.data)
        setAgendaHoje(a.data)
        setProcAtivos(p.data.length)
      })
      .finally(() => setCarregando(false))
  }, [])

  if (carregando) return <Spinner full label="Carregando painel…" />

  const podeGerarLink = temPapel('Admin', 'Recepcao', 'Profissional', 'SuperAdmin')

  return (
    <>
      <PageHeader
        titulo={`Olá, ${usuario?.nome?.split(' ')[0]}`}
        subtitulo="Aqui está o resumo do dia da clínica."
        acao={podeGerarLink && <button className="btn btn-primary" onClick={() => setModalLink(true)}><Link2 size={16} strokeWidth={2} aria-hidden /> Link de anamnese</button>}
      />

      <div className="stats">
        <div className="stat">
          <span className="stat-label">Na fila de triagem</span>
          <span className="stat-value">{fila.length}</span>
        </div>
        <div className="stat">
          <span className="stat-label">Agendamentos hoje</span>
          <span className="stat-value">{agendaHoje.length}</span>
        </div>
        <div className="stat">
          <span className="stat-label">Concluídos hoje</span>
          <span className="stat-value">{agendaHoje.filter((a) => a.status === 'Realizado').length}</span>
        </div>
        <div className="stat">
          <span className="stat-label">Procedimentos ativos</span>
          <span className="stat-value">{procAtivos}</span>
        </div>
      </div>

      <div className="grid grid-2">
        <Card>
          <div className="spread card-head">
            <h3>Fila de triagem</h3>
            <Link className="link-quiet" to="/triagem">Ver tudo <ArrowRight size={14} aria-hidden /></Link>
          </div>
          {fila.length === 0 ? (
            <p className="muted">Nenhuma solicitação pendente.</p>
          ) : (
            <div className="list">
              {fila.slice(0, 5).map((s) => (
                <Link key={s.id} to="/triagem" className="row spread list-row list-row-link">
                  <div className="stack">
                    <strong className="list-title">{s.pacienteNome}</strong>
                    <small className="muted">{s.procedimentoInteresse}</small>
                  </div>
                  <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                    <SeloAlertas impede={s.qtdImpedimentos} atencao={s.qtdAtencao} />
                    <span className={`badge ${s.status === 'EmTriagem' ? 'badge-alerta' : 'badge-neutro'}`}>{rotuloStatus(s.status)}</span>
                  </div>
                </Link>
              ))}
            </div>
          )}
        </Card>

        <Card>
          <div className="spread card-head">
            <h3>Agenda de hoje</h3>
            <Link className="link-quiet" to="/agenda">Ver agenda <ArrowRight size={14} aria-hidden /></Link>
          </div>
          {agendaHoje.length === 0 ? (
            <p className="muted">Nenhum agendamento para hoje.</p>
          ) : (
            <div className="list">
              {agendaHoje.slice(0, 6).map((a) => (
                <div key={a.id} className="row spread list-row">
                  <div className="row" style={{ gap: 12 }}>
                    <span className="list-time">{formatarHora(a.inicio)}</span>
                    <div className="stack">
                      <strong className="list-title">{a.pacienteNome}</strong>
                      <small className="muted">{a.procedimentoNome} · {a.profissionalNome}</small>
                    </div>
                  </div>
                  <span className={`badge ${a.status === 'Agendado' ? 'badge-info' : a.status === 'Realizado' ? 'badge-sucesso' : 'badge-neutro'}`}>{a.status}</span>
                </div>
              ))}
            </div>
          )}
        </Card>
      </div>

      <GerarLinkModal aberto={modalLink} onFechar={() => setModalLink(false)} />
    </>
  )
}
