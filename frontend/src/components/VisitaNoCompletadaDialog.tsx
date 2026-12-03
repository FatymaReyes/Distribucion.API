import { useState, type FormEvent } from 'react'
import { AlertTriangle, X } from 'lucide-react'

interface VisitaNoCompletadaDialogProps {
  tienda: string
  isWorking: boolean
  onClose: () => void
  onConfirm: (comentario: string) => void
}

export function VisitaNoCompletadaDialog({ tienda, isWorking, onClose, onConfirm }: VisitaNoCompletadaDialogProps) {
  const [comentario, setComentario] = useState('')
  const [validationMessage, setValidationMessage] = useState<string | null>(null)

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const normalized = comentario.trim()
    if (!normalized) {
      setValidationMessage('El comentario es obligatorio.')
      return
    }
    if (normalized.length > 2000) {
      setValidationMessage('El comentario no puede exceder 2000 caracteres.')
      return
    }
    onConfirm(normalized)
  }

  return (
    <div className="fixed inset-0 z-[65] flex items-center justify-center bg-slate-950/80 p-4 backdrop-blur-sm" role="presentation">
      <section aria-labelledby="no-completada-title" aria-modal="true" className="w-full max-w-md rounded-2xl border border-white/[0.09] bg-[#0d1a2a] p-5 shadow-2xl shadow-black/40 sm:p-6" role="dialog">
        <div className="flex items-start gap-3">
          <span className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-amber-300/10 text-amber-200"><AlertTriangle size={18} /></span>
          <div className="min-w-0 flex-1">
            <h2 className="text-sm font-semibold text-white" id="no-completada-title">Marcar visita como no completada</h2>
            <p className="mt-2 text-xs leading-relaxed text-slate-400">{tienda} · Esta acción finaliza la visita y requiere un comentario.</p>
          </div>
          <button aria-label="Cerrar diálogo" className="rounded-lg p-1 text-slate-500 transition hover:bg-white/[0.06] hover:text-slate-200 disabled:opacity-50" disabled={isWorking} onClick={onClose} type="button"><X size={16} /></button>
        </div>
        <form className="mt-4" onSubmit={submit}>
          <label className="block text-[10px] font-medium text-slate-400">Comentario requerido
            <textarea autoFocus className="mt-1.5 min-h-28 w-full resize-y rounded-xl border border-white/[0.09] bg-[#091523] px-3 py-2.5 text-xs text-slate-100 outline-none placeholder:text-slate-600 focus:border-cyan-300/40 disabled:opacity-60" disabled={isWorking} maxLength={2000} onChange={(event) => { setComentario(event.target.value); setValidationMessage(null) }} placeholder="Describe por qué no pudo completarse la visita" required value={comentario} />
          </label>
          <div className="mt-1 flex justify-between text-[9px] text-slate-600"><span className="text-rose-200">{validationMessage}</span><span>{comentario.length}/2000</span></div>
          <div className="mt-5 flex justify-end gap-2">
            <button className="rounded-xl border border-white/[0.08] px-4 py-2 text-xs font-medium text-slate-300 transition hover:bg-white/[0.05] disabled:opacity-50" disabled={isWorking} onClick={onClose} type="button">Volver</button>
            <button className="rounded-xl bg-amber-300 px-4 py-2 text-xs font-semibold text-slate-950 transition hover:bg-amber-200 disabled:cursor-wait disabled:opacity-60" disabled={isWorking} type="submit">{isWorking ? 'Guardando…' : 'Confirmar'}</button>
          </div>
        </form>
      </section>
    </div>
  )
}
