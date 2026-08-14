"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { Modal } from "@/components/ui/Modal";
import {
  FinalReleaseApiError,
  getAdminUsers,
  getArsPlans,
  getArsProviders,
  saveArsPlan,
  saveArsProvider,
  savePatientInsurance,
  setArsPlanActive,
  setArsProviderActive,
} from "@/services/final-release-api";
import type { AdminUser, ArsPlan, ArsProvider } from "@/types/final-release";
import styles from "../../finalization.module.css";

type PlanForm = { id?: string; arsProviderId: string; name: string; coveragePercentage: number; copay: number; requiresAuthorization: boolean };
const emptyPlan: PlanForm = { arsProviderId: "", name: "", coveragePercentage: 80, copay: 0, requiresAuthorization: false };

export default function AdminArsPage() {
  const [providers, setProviders] = useState<ArsProvider[]>([]);
  const [plans, setPlans] = useState<ArsPlan[]>([]);
  const [patients, setPatients] = useState<AdminUser[]>([]);
  const [providerForm, setProviderForm] = useState<{ id?: string; name: string } | null>(null);
  const [planForm, setPlanForm] = useState<PlanForm | null>(null);
  const [statusTarget, setStatusTarget] = useState<{ kind: "provider" | "plan"; item: ArsProvider | ArsPlan } | null>(null);
  const [assignmentOpen, setAssignmentOpen] = useState(false);
  const [assignment, setAssignment] = useState({ patientUserId: "", arsPlanId: "", affiliateNumber: "", membershipStatus: "Activa", authorizationStatus: "Pendiente" });
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    await Promise.resolve();
    setIsLoading(true); setError("");
    try {
      const [providerItems, planItems, patientItems] = await Promise.all([getArsProviders(), getArsPlans(), getAdminUsers("Paciente")]);
      setProviders(providerItems); setPlans(planItems); setPatients(patientItems);
    } catch (loadError) { setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar el catálogo ARS."); }
    finally { setIsLoading(false); }
  }, []);
  useEffect(() => {
    let active = true;
    Promise.all([getArsProviders(), getArsPlans(), getAdminUsers("Paciente")])
      .then(([providerItems, planItems, patientItems]) => {
        if (!active) return;
        setProviders(providerItems); setPlans(planItems); setPatients(patientItems);
      })
      .catch((loadError) => { if (active) setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar el catálogo ARS."); })
      .finally(() => { if (active) setIsLoading(false); });
    return () => { active = false; };
  }, []);

  async function submitProvider(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (!providerForm) return;
    setIsSaving(true); setError("");
    try { await saveArsProvider(providerForm); setNotice(providerForm.id ? "ARS actualizada." : "ARS ficticia creada."); setProviderForm(null); await load(); }
    catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible guardar la ARS."); }
    finally { setIsSaving(false); }
  }
  async function submitPlan(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (!planForm) return;
    setIsSaving(true); setError("");
    try { await saveArsPlan(planForm); setNotice(planForm.id ? "Plan actualizado." : "Plan ficticio creado."); setPlanForm(null); await load(); }
    catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible guardar el plan."); }
    finally { setIsSaving(false); }
  }
  async function changeStatus() {
    if (!statusTarget) return;
    setIsSaving(true); setError("");
    try {
      if (statusTarget.kind === "provider") await setArsProviderActive(statusTarget.item.id, !statusTarget.item.isActive);
      else await setArsPlanActive(statusTarget.item.id, !statusTarget.item.isActive);
      setNotice(statusTarget.item.isActive ? "Registro desactivado sin eliminar afiliaciones históricas." : "Registro reactivado."); setStatusTarget(null); await load();
    } catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible cambiar el estado."); }
    finally { setIsSaving(false); }
  }
  async function submitAssignment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setIsSaving(true); setError("");
    try { await savePatientInsurance(assignment.patientUserId, assignment); setNotice("Afiliación ficticia guardada para el paciente."); setAssignmentOpen(false); await load(); }
    catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible guardar la afiliación."); }
    finally { setIsSaving(false); }
  }

  return <AdminShell><div className={styles.page}>
    <header className={styles.pageHeader}><div><p className={styles.eyebrow}>ARS simulada · HU-10</p><h1>Catálogo ficticio</h1><p className={styles.description}>Gestiona ARS, planes, cobertura, copago y autorización. Toda la información está identificada como simulación académica.</p></div><button className={styles.primaryButton} type="button" onClick={() => setAssignmentOpen(true)}>Asignar a paciente</button></header>
    {notice ? <p className={styles.notice} role="status">{notice}</p> : null}{error && !providerForm && !planForm && !assignmentOpen ? <p className={styles.error} role="alert">{error}</p> : null}
    {isLoading ? <div className={styles.empty}>Cargando catálogo…</div> : <div className={styles.split}>
      <section className={styles.section}><div className={styles.sectionHeader}><div><h2>ARS</h2><p className={styles.muted}>Proveedores ficticios</p></div><button className={styles.secondaryButton} type="button" onClick={() => setProviderForm({ name: "" })}>Crear ARS</button></div><div className={styles.list}>{providers.length === 0 ? <div className={styles.empty}>Sin ARS registradas.</div> : providers.map((provider) => <article className={styles.listItem} key={provider.id}><div><strong>{provider.name}</strong><span>Simulación académica</span></div><div className={styles.actions}><span className={provider.isActive ? styles.statusActive : styles.statusInactive}>{provider.isActive ? "Activa" : "Inactiva"}</span><button className={styles.quietButton} type="button" onClick={() => setProviderForm({ id: provider.id, name: provider.name })}>Editar</button><button className={styles.quietButton} type="button" onClick={() => setStatusTarget({ kind: "provider", item: provider })}>{provider.isActive ? "Desactivar" : "Activar"}</button></div></article>)}</div></section>
      <section className={styles.section}><div className={styles.sectionHeader}><div><h2>Planes</h2><p className={styles.muted}>Cobertura y copago ficticios</p></div><button className={styles.secondaryButton} type="button" onClick={() => setPlanForm(emptyPlan)}>Crear plan</button></div><div className={styles.list}>{plans.length === 0 ? <div className={styles.empty}>Sin planes registrados.</div> : plans.map((plan) => <article className={styles.listItem} key={plan.id}><div><strong>{plan.name}</strong><span>{`${plan.arsProviderName} · ${plan.coveragePercentage}% · RD$${plan.copay}`}</span></div><div className={styles.actions}><span className={plan.isActive ? styles.statusActive : styles.statusInactive}>{plan.isActive ? "Activo" : "Inactivo"}</span><button className={styles.quietButton} type="button" onClick={() => setPlanForm({ ...plan })}>Editar</button><button className={styles.quietButton} type="button" onClick={() => setStatusTarget({ kind: "plan", item: plan })}>{plan.isActive ? "Desactivar" : "Activar"}</button></div></article>)}</div></section>
    </div>}

    <Modal isOpen={Boolean(providerForm)} title={providerForm?.id ? "Editar ARS ficticia" : "Crear ARS ficticia"} description="El registro se identificará siempre como simulación académica." onClose={() => !isSaving && setProviderForm(null)}><form className={styles.modalForm} onSubmit={submitProvider}>{error ? <p className={styles.error} role="alert">{error}</p> : null}<label className={styles.field}><span>Nombre</span><input id="ars-provider-name" value={providerForm?.name ?? ""} onChange={(event) => setProviderForm((current) => current ? { ...current, name: event.target.value } : current)} required /></label><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setProviderForm(null)}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>Guardar</button></div></form></Modal>
    <Modal isOpen={Boolean(planForm)} title={planForm?.id ? "Editar plan ficticio" : "Crear plan ficticio"} description="Configura cobertura, copago y requisito de autorización." onClose={() => !isSaving && setPlanForm(null)}><form className={styles.modalForm} onSubmit={submitPlan}>{error ? <p className={styles.error} role="alert">{error}</p> : null}<label className={styles.field}><span>ARS</span><select id="ars-plan-provider" value={planForm?.arsProviderId ?? ""} onChange={(event) => setPlanForm((current) => current ? { ...current, arsProviderId: event.target.value } : current)} required><option value="">Seleccionar</option>{providers.filter((item) => item.isActive || item.id === planForm?.arsProviderId).map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label className={styles.field}><span>Nombre del plan</span><input id="ars-plan-name" value={planForm?.name ?? ""} onChange={(event) => setPlanForm((current) => current ? { ...current, name: event.target.value } : current)} required /></label><div className={styles.formGrid}><label className={styles.field}><span>Cobertura %</span><input id="ars-plan-coverage" type="number" min={0} max={100} step="0.01" value={planForm?.coveragePercentage ?? 0} onChange={(event) => setPlanForm((current) => current ? { ...current, coveragePercentage: Number(event.target.value) } : current)} required /></label><label className={styles.field}><span>Copago RD$</span><input id="ars-plan-copay" type="number" min={0} step="0.01" value={planForm?.copay ?? 0} onChange={(event) => setPlanForm((current) => current ? { ...current, copay: Number(event.target.value) } : current)} required /></label></div><label className={styles.field}><span><input type="checkbox" checked={planForm?.requiresAuthorization ?? false} onChange={(event) => setPlanForm((current) => current ? { ...current, requiresAuthorization: event.target.checked } : current)} /> Requiere autorización</span></label><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setPlanForm(null)}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>Guardar</button></div></form></Modal>
    <Modal isOpen={assignmentOpen} title="Asignar afiliación ficticia" description="Asocia un paciente con un plan simulado. No se consulta una ARS real." onClose={() => !isSaving && setAssignmentOpen(false)}><form className={styles.modalForm} onSubmit={submitAssignment}>{error ? <p className={styles.error} role="alert">{error}</p> : null}<label className={styles.field}><span>Paciente</span><select id="insurance-patient" value={assignment.patientUserId} onChange={(event) => setAssignment({ ...assignment, patientUserId: event.target.value })} required><option value="">Seleccionar</option>{patients.map((patient) => <option key={patient.id} value={patient.id}>{`${patient.firstName} ${patient.lastName} · ${patient.email}`}</option>)}</select></label><label className={styles.field}><span>Plan activo</span><select id="insurance-plan" value={assignment.arsPlanId} onChange={(event) => setAssignment({ ...assignment, arsPlanId: event.target.value })} required><option value="">Seleccionar</option>{plans.filter((plan) => plan.isActive).map((plan) => <option key={plan.id} value={plan.id}>{`${plan.arsProviderName} · ${plan.name}`}</option>)}</select></label><label className={styles.field}><span>Número de afiliado ficticio</span><input id="insurance-affiliate" value={assignment.affiliateNumber} onChange={(event) => setAssignment({ ...assignment, affiliateNumber: event.target.value })} required /></label><div className={styles.formGrid}><label className={styles.field}><span>Afiliación</span><select id="insurance-membership" value={assignment.membershipStatus} onChange={(event) => setAssignment({ ...assignment, membershipStatus: event.target.value })}><option>Activa</option><option>Inactiva</option></select></label><label className={styles.field}><span>Autorización</span><select id="insurance-authorization" value={assignment.authorizationStatus} onChange={(event) => setAssignment({ ...assignment, authorizationStatus: event.target.value })}><option>NoRequerida</option><option>Pendiente</option><option>Autorizada</option><option>Rechazada</option></select></label></div><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setAssignmentOpen(false)}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>Guardar afiliación</button></div></form></Modal>
    <Modal isOpen={Boolean(statusTarget)} title={statusTarget?.item.isActive ? "Confirmar desactivación" : "Confirmar activación"} description="La acción conserva todos los registros relacionados." onClose={() => !isSaving && setStatusTarget(null)}><div className={styles.modalForm}><p>{statusTarget?.item.isActive ? "El registro dejará de estar disponible para nuevas asignaciones." : "El registro volverá a estar disponible cuando sus dependencias estén activas."}</p><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setStatusTarget(null)}>Volver</button><button className={statusTarget?.item.isActive ? styles.dangerButton : styles.primaryButton} type="button" onClick={() => void changeStatus()} disabled={isSaving}>Confirmar</button></div></div></Modal>
  </div></AdminShell>;
}
