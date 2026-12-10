import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { TrocarSenhaModal } from './TrocarSenhaModal'
import type { Papel } from '../api/types'
import { iniciais } from '../lib/format'
import { ehDemo } from '../lib/ambiente'
import { CalendarDays, Inbox, Megaphone, KeyRound, LayoutDashboard, LogOut, Menu, Sparkles, UserCog, Users, type LucideIcon } from 'lucide-react'
import { MARCA_MONOGRAMA, MARCA_NOME } from '../lib/marca'

interface ItemMenu {
  para: string
  rotulo: string
  icone: LucideIcon
  papeis?: Papel[]
}

const MENU: ItemMenu[] = [
  { para: '/', rotulo: 'Painel', icone: LayoutDashboard },
  { para: '/triagem', rotulo: 'Triagem', icone: Inbox },
  { para: '/agenda', rotulo: 'Agenda', icone: CalendarDays },
  { para: '/pacientes', rotulo: 'Pacientes', icone: Users },
  { para: '/catalogo', rotulo: 'Catálogo', icone: Sparkles },
  { para: '/divulgacao', rotulo: 'Divulgação', icone: Megaphone },
  { para: '/equipe', rotulo: 'Equipe', icone: UserCog, papeis: ['Admin', 'SuperAdmin'] },
]

const PAPEL_ROTULO: Record<Papel, string> = {
  Admin: 'Administrador',
  Profissional: 'Profissional',
  Recepcao: 'Recepção',
  SuperAdmin: 'Suporte',
}

export function Layout() {
  const { usuario, logout, temPapel } = useAuth()
  const navigate = useNavigate()
  const [menuAberto, setMenuAberto] = useState(false)
  const [trocarSenha, setTrocarSenha] = useState(false)

  const sair = () => {
    logout()
    navigate('/login')
  }

  const itensVisiveis = MENU.filter((i) => !i.papeis || temPapel(...i.papeis))

  return (
    <div className="app-shell">
      <aside className={`sidebar ${menuAberto ? 'sidebar-open' : ''}`}>
        <div className="brand">
          <span className="brand-mark">{MARCA_MONOGRAMA}</span>
          <div>
            <strong>{MARCA_NOME}</strong>
            <small>CRM · Estética</small>
          </div>
        </div>

        <nav className="nav">
          {itensVisiveis.map((i) => (
            <NavLink
              key={i.para}
              to={i.para}
              end={i.para === '/'}
              className={({ isActive }) => `nav-item ${isActive ? 'nav-item-active' : ''}`}
              onClick={() => setMenuAberto(false)}
            >
              <i.icone className="nav-icon" size={18} strokeWidth={1.75} aria-hidden />
              {i.rotulo}
            </NavLink>
          ))}
        </nav>

        <div className="sidebar-foot">
          <div className="user-chip">
            <span className="avatar">{usuario ? iniciais(usuario.nome) : '?'}</span>
            <div className="user-chip-info">
              <strong>{usuario?.nome}</strong>
              <small>{usuario ? PAPEL_ROTULO[usuario.papel] : ''}</small>
            </div>
          </div>
          <button className="btn btn-ghost btn-block" onClick={() => setTrocarSenha(true)}>
            <KeyRound size={15} strokeWidth={1.75} aria-hidden /> Trocar senha
          </button>
          <button className="btn btn-ghost btn-block" onClick={sair}>
            <LogOut size={15} strokeWidth={1.75} aria-hidden /> Sair
          </button>
        </div>
      </aside>

      <TrocarSenhaModal aberto={trocarSenha} onFechar={() => setTrocarSenha(false)} />

      <div className="main">
        {/* Topo só no celular (menu + marca); no desktop a barra lateral já tem tudo. */}
        <header className="topbar only-mobile">
          <button className="icon-btn" onClick={() => setMenuAberto((v) => !v)} aria-label="Menu">
            <Menu size={20} strokeWidth={1.75} />
          </button>
          <span className="brand-mark brand-mark-sm">{MARCA_MONOGRAMA}</span>
          <strong className="topbar-title">{MARCA_NOME}</strong>
        </header>
        {ehDemo && (
          <div className="demo-banner" role="note">
            Ambiente de demonstração · todos os dados são fictícios e são recriados periodicamente
          </div>
        )}
        <main className="content">
          <Outlet />
        </main>
      </div>

      {menuAberto && <div className="backdrop only-mobile" onClick={() => setMenuAberto(false)} />}
    </div>
  )
}
