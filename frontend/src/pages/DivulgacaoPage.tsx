import { TrendingUp } from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import QRCode from 'qrcode'
import { clinicaApi, relatoriosApi } from '../api/services'
import { mensagemErro } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'
import { Card, EmptyState, Field, PageHeader } from '../components/ui'
import { Spinner } from '../components/Spinner'
import { rotuloOrigem } from '../lib/format'
import type { LinkPublicoDto, RelatorioOrigensDto } from '../api/types'

const CANAIS: { origem: string; rotulo: string; dica: string }[] = [
  { origem: 'instagram', rotulo: 'Bio do Instagram', dica: 'Cole no campo “site” do perfil.' },
  { origem: 'anuncio', rotulo: 'Anúncio pago', dica: 'Use como destino do anúncio no Instagram/Facebook.' },
  { origem: 'qrcode', rotulo: 'QR code', dica: 'Balcão, cartaz, cartão de visita.' },
  { origem: 'whatsapp', rotulo: 'WhatsApp', dica: 'Status, perfil comercial ou mensagem automática.' },
]

const PERIODOS = [7, 30, 90]

/** Link fixo da clínica (com origem por canal), QR code e painel de onde vêm os leads. */
export function DivulgacaoPage() {
  const toast = useToast()
  const { temPapel } = useAuth()
  const ehAdmin = temPapel('Admin', 'SuperAdmin')

  const [link, setLink] = useState<LinkPublicoDto | null>(null)
  const [codigo, setCodigo] = useState('')
  const [salvando, setSalvando] = useState(false)
  const [canalQr, setCanalQr] = useState('qrcode')
  const [qr, setQr] = useState('')

  const [dias, setDias] = useState(30)
  const [painel, setPainel] = useState<RelatorioOrigensDto | null>(null)
  const [carregandoPainel, setCarregandoPainel] = useState(true)

  useEffect(() => {
    clinicaApi.linkPublico()
      .then((r) => { setLink(r.data); setCodigo(r.data.codigo ?? '') })
      .catch((e) => toast.erro(mensagemErro(e)))
  }, [toast])

  useEffect(() => {
    setCarregandoPainel(true)
    const ate = new Date()
    const de = new Date(ate.getTime() - dias * 864e5)
    relatoriosApi.origens(de.toISOString(), ate.toISOString())
      .then((r) => setPainel(r.data))
      .catch((e) => toast.erro(mensagemErro(e)))
      .finally(() => setCarregandoPainel(false))
  }, [dias, toast])

  // O link é montado a partir do endereço em que o sistema está aberto (o mesmo do link da equipe).
  const base = link?.codigo ? `${location.origin}/anamnese/c/${link.codigo}` : ''
  const urlDe = (origem: string) => `${base}?origem=${origem}`
  const urlQr = base ? urlDe(canalQr) : ''

  useEffect(() => {
    if (!urlQr) { setQr(''); return }
    QRCode.toDataURL(urlQr, { width: 640, margin: 2, color: { dark: '#2b1d2f', light: '#ffffff' } })
      .then(setQr)
      .catch(() => setQr(''))
  }, [urlQr])

  const salvar = async (ativo: boolean) => {
    setSalvando(true)
    try {
      const r = await clinicaApi.configurarLinkPublico(codigo.trim().toLowerCase(), ativo)
      setLink(r.data)
      setCodigo(r.data.codigo ?? '')
      toast.sucesso(ativo ? 'Link fixo ativo. Já pode divulgar.' : 'Link fixo desligado.')
    } catch (e) {
      toast.erro(mensagemErro(e))
    } finally {
      setSalvando(false)
    }
  }

  const copiar = async (url: string) => {
    await navigator.clipboard.writeText(url)
    toast.info('Link copiado.')
  }

  const maiorTotal = useMemo(() => Math.max(1, ...(painel?.origens.map((o) => o.total) ?? [1])), [painel])
  const taxaGeral = painel && painel.total > 0 ? Math.round((1000 * painel.agendadas) / painel.total) / 10 : 0

  return (
    <>
      <PageHeader
        titulo="Divulgação"
        subtitulo="Link fixo para as redes sociais, QR code e de onde vêm as novas pacientes."
      />

      <div className="grid grid-2" style={{ alignItems: 'start' }}>
        <Card>
          <h3 style={{ marginTop: 0 }}>Link fixo da clínica</h3>
          <p className="muted" style={{ marginBottom: 14 }}>
            Qualquer pessoa abre, escolhe o procedimento e preenche a anamnese. Cada envio cai na fila de triagem
            com a origem marcada.
          </p>

          {!link ? <Spinner label="Carregando…" /> : (
            <>
              {ehAdmin ? (
                <Field label="Código do link" hint="Letras minúsculas, números e hífen. Ex.: essenza">
                  <div style={{ display: 'flex', gap: 8 }}>
                    <input value={codigo} onChange={(e) => setCodigo(e.target.value)} placeholder="essenza" className="mono" />
                    <button className="btn btn-primary" disabled={salvando || !codigo.trim()} onClick={() => salvar(true)}>
                      {link.ativo ? 'Salvar' : 'Ativar'}
                    </button>
                    {link.ativo && (
                      <button className="btn btn-ghost" disabled={salvando} onClick={() => salvar(false)}>Desligar</button>
                    )}
                  </div>
                </Field>
              ) : !link.ativo && (
                <div className="alert alert-info">O link fixo ainda não foi ativado. Peça ao administrador da clínica.</div>
              )}

              {link.ativo && base && (
                <div className="canais">
                  {CANAIS.map((c) => (
                    <div key={c.origem} className="canal">
                      <div>
                        <strong>{c.rotulo}</strong>
                        <small className="muted" style={{ display: 'block' }}>{c.dica}</small>
                        <input readOnly value={urlDe(c.origem)} className="mono" onFocus={(e) => e.target.select()} />
                      </div>
                      <button className="btn btn-soft btn-sm" onClick={() => copiar(urlDe(c.origem))}>Copiar</button>
                    </div>
                  ))}
                </div>
              )}
              {!link.ativo && link.codigo && <p className="muted">O link está desligado: quem abrir verá “Link indisponível”.</p>}
            </>
          )}
        </Card>

        <Card>
          <h3 style={{ marginTop: 0 }}>QR code</h3>
          {!link?.ativo || !qr ? (
            <EmptyState icone="▦" titulo="Ative o link fixo" texto="O QR code aparece aqui assim que o link estiver ativo." />
          ) : (
            <div style={{ display: 'flex', gap: 18, alignItems: 'center', flexWrap: 'wrap' }}>
              <img src={qr} alt={`QR code do link: ${urlQr}`} width={200} height={200} style={{ borderRadius: 12, border: '1px solid var(--line)' }} />
              <div style={{ flex: 1, minWidth: 180 }}>
                <Field label="Origem marcada no QR code">
                  <select value={canalQr} onChange={(e) => setCanalQr(e.target.value)}>
                    {CANAIS.map((c) => <option key={c.origem} value={c.origem}>{c.rotulo}</option>)}
                  </select>
                </Field>
                <a className="btn btn-primary" href={qr} download={`qrcode-${link.codigo}-${canalQr}.png`}>Baixar PNG</a>
                <p className="muted" style={{ marginTop: 10, fontSize: 13 }}>Imprima no balcão, no cartaz ou no cartão de visita.</p>
              </div>
            </div>
          )}
        </Card>
      </div>

      <Card style={{ marginTop: 18 }}>
        <div className="toolbar" style={{ justifyContent: 'space-between' }}>
          <div>
            <h3 style={{ margin: 0 }}>De onde vêm as pacientes</h3>
            <p className="muted">Solicitações recebidas por canal e quantas viraram agendamento.</p>
          </div>
          <div className="chips">
            {PERIODOS.map((p) => (
              <button key={p} className={`chip ${dias === p ? 'chip-active' : ''}`} onClick={() => setDias(p)}>
                Últimos {p} dias
              </button>
            ))}
          </div>
        </div>

        {carregandoPainel ? <Spinner label="Carregando…" /> : !painel || painel.total === 0 ? (
          <EmptyState icone={<TrendingUp size={34} strokeWidth={1.5} />} titulo="Sem solicitações no período" texto="Divulgue o link fixo para começar a medir." />
        ) : (
          <>
            <div className="grid grid-3" style={{ marginBottom: 18 }}>
              <div className="stat"><div className="stat-value">{painel.total}</div><div className="stat-label">Solicitações recebidas</div></div>
              <div className="stat"><div className="stat-value">{painel.agendadas}</div><div className="stat-label">Viraram agendamento</div></div>
              <div className="stat"><div className="stat-value">{taxaGeral.toLocaleString('pt-BR')}%</div><div className="stat-label">Taxa de agendamento</div></div>
            </div>
            <div className="table-wrap">
              <table className="data">
                <thead>
                  <tr>
                    <th>Origem</th>
                    <th style={{ width: '32%' }}>Solicitações</th>
                    <th>Agendadas</th>
                    <th>Recusadas</th>
                    <th>Em aberto</th>
                    <th>Taxa de agendamento</th>
                  </tr>
                </thead>
                <tbody>
                  {painel.origens.map((o) => (
                    <tr key={o.origem}>
                      <td><strong style={{ color: 'var(--plum)' }}>{rotuloOrigem(o.origem)}</strong></td>
                      <td>
                        <div className="barra-wrap">
                          <div className="barra" style={{ width: `${(100 * o.total) / maiorTotal}%` }} />
                          <span>{o.total}</span>
                        </div>
                      </td>
                      <td>{o.agendadas}</td>
                      <td>{o.recusadas}</td>
                      <td>{o.emAberto}</td>
                      <td>{o.taxaAgendamento.toLocaleString('pt-BR')}%</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </Card>
    </>
  )
}
