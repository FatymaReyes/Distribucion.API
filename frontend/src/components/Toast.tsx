import { CircleAlert, CircleCheck, X } from 'lucide-react'

export interface ToastMessage {
  title: string
  message: string
  tone: 'success' | 'error'
}

interface ToastProps extends ToastMessage {
  onDismiss: () => void
}

export function Toast({ title, message, tone, onDismiss }: ToastProps) {
  const isError = tone === 'error'
  const Icon = isError ? CircleAlert : CircleCheck

  return (
    <div
      aria-live={isError ? 'assertive' : 'polite'}
      className={`fixed right-4 top-20 z-[70] flex w-[min(420px,calc(100vw-2rem))] items-start gap-3 rounded-2xl border p-4 shadow-2xl shadow-black/30 ${isError ? 'border-rose-300/20 bg-[#241823]' : 'border-emerald-300/20 bg-[#10251f]'}`}
      role={isError ? 'alert' : 'status'}
    >
      <Icon className={isError ? 'mt-0.5 shrink-0 text-rose-300' : 'mt-0.5 shrink-0 text-emerald-300'} size={18} />
      <div className="min-w-0 flex-1">
        <p className="text-xs font-semibold text-slate-100">{title}</p>
        <p className="mt-1 text-[11px] leading-relaxed text-slate-400">{message}</p>
      </div>
      <button aria-label="Cerrar notificación" className="rounded-lg p-1 text-slate-500 transition hover:bg-white/[0.06] hover:text-slate-200" onClick={onDismiss} type="button">
        <X size={15} />
      </button>
    </div>
  )
}
