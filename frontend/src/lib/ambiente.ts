/**
 * Ambiente de demonstração. Dois jeitos de ligar:
 * - build com VITE_DEMO=true (imagem única em hospedagem gratuita, deploy/Dockerfile.single);
 * - subdomínio começando com "demo." (deploy/docker-compose.demo.yml, que usa o mesmo build da produção).
 */
export const ehDemo = import.meta.env.VITE_DEMO === 'true' || window.location.hostname.startsWith('demo.')

/** Mostrar atalhos de login com as contas públicas: só na demo e no `npm run dev`. */
export const mostrarContasDemo = ehDemo || import.meta.env.DEV

export const CONTAS_DEMO = [
  { papel: 'Admin', email: 'admin@clinica.local', descricao: 'vê tudo, gerencia equipe' },
  { papel: 'Recepção', email: 'recepcao@clinica.local', descricao: 'triagem e agenda' },
  { papel: 'Profissional', email: 'profissional@clinica.local', descricao: 'atendimentos e mídia' },
] as const

export const SENHA_DEMO = 'Admin@123'
