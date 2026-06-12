import { Component, computed, inject, input, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { apiErrorMessages } from '../../core/api-error';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { PatientDetailDto, PrescriptionDto, PrescriptionItemDto, RecordEntryDto } from '../../core/models';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

type Tab = 'overview' | 'history' | 'prescriptions';
type State = 'loading' | 'ready' | 'error' | 'forbidden';

/** Patient record (mockup screen 2): header card, tabs, vitals sidebar.
 *  Doctors can add consultations and prescriptions; patients are read-only; admin never reaches clinical tabs (403). */
@Component({
  selector: 'mt-patient-detail',
  imports: [DatePipe, DecimalPipe, FormsModule, StatusBadgeComponent],
  template: `
    @switch (state()) {
      @case ('loading') { <div class="skeleton" style="height: 420px"></div> }
      @case ('error') {
        <div class="state-box card">
          <p class="err">{{ lang.t().common.error }}</p>
          <button class="btn btn-outline" (click)="load()">{{ lang.t().common.retry }}</button>
        </div>
      }
      @case ('forbidden') {
        <div class="state-box card"><p class="err">403</p>{{ lang.t().common.error }}</div>
      }
      @case ('ready') {
        <div class="card head-card">
          <span class="avatar avatar-green big">{{ initials() }}</span>
          <div class="head-info">
            <div class="name-row">
              <h1>{{ patient()!.fullName }}</h1>
              <span class="badge" [class.badge-active]="patient()!.isActive" [class.badge-inactive]="!patient()!.isActive">
                {{ patient()!.isActive ? lang.t().patients.active : lang.t().patients.inactive }}
              </span>
            </div>
            <p class="meta num">
              {{ age() }} {{ lang.t().patients.yrs }} · {{ patient()!.patientCode }}
              @if (patient()!.bloodType) { · {{ lang.t().patientDetail.bloodType }} {{ patient()!.bloodType }} }
              @if (patient()!.allergiesNote) { · <span class="allergy">{{ lang.t().patientDetail.allergies }}: {{ patient()!.allergiesNote }}</span> }
            </p>
          </div>
          @if (auth.role() === 'Doctor') {
            <div class="head-actions">
              <button class="btn btn-primary" (click)="recordFormOpen.set(true)">{{ lang.t().patientDetail.newEntry }}</button>
            </div>
          }
        </div>

        <div class="tabs" role="tablist">
          <button role="tab" [attr.aria-selected]="tab() === 'overview'" [class.on]="tab() === 'overview'" (click)="tab.set('overview')">
            {{ lang.t().patientDetail.tabs.overview }}
          </button>
          @if (canSeeClinical()) {
            <button role="tab" [attr.aria-selected]="tab() === 'history'" [class.on]="tab() === 'history'" (click)="tab.set('history')">
              {{ lang.t().patientDetail.tabs.history }}
            </button>
            <button role="tab" [attr.aria-selected]="tab() === 'prescriptions'" [class.on]="tab() === 'prescriptions'" (click)="tab.set('prescriptions')">
              {{ lang.t().patientDetail.tabs.prescriptions }}
            </button>
          }
        </div>

        <div class="layout">
          <div class="main">
            @switch (tab()) {
              @case ('overview') {
                <div class="card">
                  <dl class="facts">
                    <div><dt>{{ lang.t().patientDetail.email }}</dt><dd>{{ patient()!.email }}</dd></div>
                    <div><dt>{{ lang.t().patientDetail.phone }}</dt><dd class="num">{{ patient()!.phone ?? '—' }}</dd></div>
                    <div><dt>{{ lang.t().patientDetail.born }}</dt><dd class="num">{{ patient()!.dateOfBirth | date:'longDate':undefined:lang.dateLocale() }}</dd></div>
                    <div><dt>{{ lang.t().patientDetail.bloodType }}</dt><dd class="num">{{ patient()!.bloodType ?? '—' }}</dd></div>
                    <div><dt>{{ lang.t().patientDetail.allergies }}</dt><dd>{{ patient()!.allergiesNote ?? '—' }}</dd></div>
                  </dl>
                </div>
              }
              @case ('history') {
                @if (records().length === 0) {
                  <div class="state-box card">{{ lang.t().patientDetail.historyEmpty }}</div>
                }
                @for (r of records(); track r.id) {
                  <article class="card entry">
                    <div class="entry-head">
                      <h3>{{ r.title }}</h3>
                      <time class="num">{{ r.occurredAtUtc | date:'MMM d, y':undefined:lang.dateLocale() }}</time>
                    </div>
                    @if (r.diagnosis) { <p class="diagnosis">{{ r.diagnosis }}</p> }
                    <p class="notes">{{ r.notes }}</p>
                    <p class="by">{{ r.doctorName }} · {{ lang.specialty(r.specialty) }}</p>
                  </article>
                }
              }
              @case ('prescriptions') {
                @if (auth.role() === 'Doctor' && records().length > 0) {
                  <button class="btn btn-outline" style="margin-bottom: 14px" (click)="rxFormOpen.set(true)">
                    {{ lang.t().patientDetail.newPrescription }}
                  </button>
                }
                @if (prescriptions().length === 0) {
                  <div class="state-box card">{{ lang.t().patientDetail.rxEmpty }}</div>
                }
                @for (rx of prescriptions(); track rx.id) {
                  <article class="card entry">
                    <div class="entry-head">
                      <mt-status-badge [status]="rx.status" />
                      <time class="num">{{ rx.createdAtUtc | date:'MMM d, y':undefined:lang.dateLocale() }}</time>
                    </div>
                    <ul class="rx-items">
                      @for (item of rx.items; track $index) {
                        <li>
                          <strong>{{ item.drugName }}</strong> {{ item.dose }} · {{ item.frequency }}
                          @if (item.durationDays) { · {{ item.durationDays }}d }
                          @if (item.instructions) { <span class="dim">— {{ item.instructions }}</span> }
                        </li>
                      }
                    </ul>
                    <div class="rx-foot">
                      <p class="by">
                        {{ rx.doctorName }}
                        @if (rx.signedAtUtc) {
                          · {{ lang.t().patientDetail.signedBy }} {{ rx.signedAtUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}
                        }
                      </p>
                      @if (rx.status === 'Draft' && auth.role() === 'Doctor') {
                        <button class="btn btn-primary btn-sm" [disabled]="busy()" (click)="sign(rx)">
                          {{ busy() ? lang.t().rxForm.signing : lang.t().rxForm.sign }}
                        </button>
                      }
                    </div>
                    <p class="note dim">{{ rx.status === 'Draft' ? lang.t().rxForm.draftNote : lang.t().rxForm.signedNote }}</p>
                  </article>
                }
              }
            }
          </div>

          @if (canSeeClinical() && latestVitals(); as vitals) {
            <aside class="side">
              <div class="card vitals">
                <p class="side-title">{{ lang.t().patientDetail.vitalsTitle }}</p>
                <dl>
                  @if (vitals.bpSystolic) {
                    <div><dt>{{ lang.t().patientDetail.bp }}</dt><dd class="num">{{ vitals.bpSystolic }}/{{ vitals.bpDiastolic }}</dd></div>
                  }
                  @if (vitals.heartRate) {
                    <div><dt>{{ lang.t().patientDetail.hr }}</dt><dd class="num">{{ vitals.heartRate }} bpm</dd></div>
                  }
                  @if (vitals.weightKg) {
                    <div><dt>{{ lang.t().patientDetail.weight }}</dt><dd class="num">{{ vitals.weightKg | number:'1.0-1' }} kg</dd></div>
                  }
                  @if (vitals.spO2) {
                    <div><dt>{{ lang.t().patientDetail.spo2 }}</dt><dd class="num">{{ vitals.spO2 }}%</dd></div>
                  }
                </dl>
              </div>
              <div class="card">
                <p class="side-title">{{ lang.t().patientDetail.activeMedication }}</p>
                @if (activeMedication().length === 0) {
                  <p class="dim" style="font-size: 13px">{{ lang.t().patientDetail.noMedication }}</p>
                }
                <ul class="meds">
                  @for (m of activeMedication(); track $index) {
                    <li>💊 {{ m.drugName }} {{ m.dose }} · <span class="dim">{{ m.frequency }}</span></li>
                  }
                </ul>
              </div>
            </aside>
          }
        </div>

        <!-- ── New consultation modal ── -->
        @if (recordFormOpen()) {
          <div class="overlay" (click)="recordFormOpen.set(false)">
            <div class="modal card" (click)="$event.stopPropagation()">
              <h2>{{ lang.t().recordForm.title }}</h2>
              <div class="field"><label>{{ lang.t().recordForm.entryTitle }}</label><input [(ngModel)]="rec.title"></div>
              <div class="field"><label>{{ lang.t().recordForm.notes }}</label><textarea [(ngModel)]="rec.notes"></textarea></div>
              <div class="field"><label>{{ lang.t().recordForm.diagnosis }} ({{ lang.t().common.optional }})</label><input [(ngModel)]="rec.diagnosis"></div>
              <p class="side-title">{{ lang.t().recordForm.vitalsSection }}</p>
              <div class="vit-grid">
                <div class="field"><label>{{ lang.t().recordForm.bpSys }}</label><input type="number" min="50" max="300" [(ngModel)]="rec.bpSystolic"></div>
                <div class="field"><label>{{ lang.t().recordForm.bpDia }}</label><input type="number" min="30" max="200" [(ngModel)]="rec.bpDiastolic"></div>
                <div class="field"><label>{{ lang.t().recordForm.heartRate }}</label><input type="number" min="20" max="300" [(ngModel)]="rec.heartRate"></div>
                <div class="field"><label>{{ lang.t().recordForm.weightKg }}</label><input type="number" min="1" max="500" [(ngModel)]="rec.weightKg"></div>
                <div class="field"><label>{{ lang.t().recordForm.spo2 }}</label><input type="number" min="50" max="100" [(ngModel)]="rec.spO2"></div>
              </div>
              @if (errors().length) {
                <ul class="error">@for (msg of errors(); track $index) { <li>{{ msg }}</li> }</ul>
              }
              <div class="modal-actions">
                <button class="btn btn-outline" (click)="recordFormOpen.set(false)">{{ lang.t().common.cancel }}</button>
                <button class="btn btn-primary" [disabled]="!rec.title.trim() || !rec.notes.trim() || busy()" (click)="saveRecord()">
                  {{ busy() ? lang.t().recordForm.saving : lang.t().recordForm.save }}
                </button>
              </div>
            </div>
          </div>
        }

        <!-- ── New prescription modal ── -->
        @if (rxFormOpen()) {
          <div class="overlay" (click)="rxFormOpen.set(false)">
            <div class="modal card" (click)="$event.stopPropagation()">
              <h2>{{ lang.t().rxForm.title }}</h2>
              @for (item of rxItems; track $index; let i = $index) {
                <div class="rx-row">
                  <div class="field"><label>{{ lang.t().rxForm.drug }}</label><input [(ngModel)]="item.drugName"></div>
                  <div class="field"><label>{{ lang.t().rxForm.dose }}</label><input [(ngModel)]="item.dose"></div>
                  <div class="field"><label>{{ lang.t().rxForm.frequency }}</label><input [(ngModel)]="item.frequency"></div>
                  <div class="field"><label>{{ lang.t().rxForm.durationDays }}</label><input type="number" [(ngModel)]="item.durationDays"></div>
                  @if (rxItems.length > 1) {
                    <button class="btn btn-outline btn-sm rm" (click)="rxItems.splice(i, 1)">{{ lang.t().rxForm.removeItem }}</button>
                  }
                </div>
              }
              <button class="btn btn-outline btn-sm" (click)="addRxItem()">{{ lang.t().rxForm.addItem }}</button>
              @if (errors().length) {
                <ul class="error">@for (msg of errors(); track $index) { <li>{{ msg }}</li> }</ul>
              }
              <div class="modal-actions">
                <button class="btn btn-outline" (click)="rxFormOpen.set(false)">{{ lang.t().common.cancel }}</button>
                <button class="btn btn-primary" [disabled]="!rxValid() || busy()" (click)="saveRx()">
                  {{ busy() ? lang.t().rxForm.creating : lang.t().rxForm.createDraft }}
                </button>
              </div>
            </div>
          </div>
        }
      }
    }
  `,
  styles: `
    .head-card { display: flex; align-items: center; gap: 18px; flex-wrap: wrap; margin-bottom: 16px; }
    .avatar.big { width: 60px; height: 60px; font-size: 20px; }
    .head-info { flex: 1; min-width: 240px; }
    .name-row { display: flex; align-items: center; gap: 10px; }
    .meta { font-size: 13px; color: var(--ink-dim); }
    .allergy { color: var(--rose-600); font-weight: 600; }
    .tabs { display: flex; gap: 4px; border-bottom: 1px solid var(--border); margin-bottom: 18px; }
    .tabs button {
      background: none; border: none; cursor: pointer;
      font: 600 14px var(--font); color: var(--ink-dim);
      padding: 10px 16px; border-bottom: 2px solid transparent; margin-bottom: -1px;
    }
    .tabs button.on { color: var(--trust-700); border-color: var(--trust-600); }
    .layout { display: grid; grid-template-columns: 1fr 280px; gap: 18px; align-items: start; }
    @media (max-width: 900px) { .layout { grid-template-columns: 1fr; } }
    .main { display: flex; flex-direction: column; gap: 12px; }
    .entry { transition: border-color 130ms ease; }
    .entry:hover { border-color: var(--trust-600); }
    .entry-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px; }
    .entry-head time { font-size: 12px; color: var(--ink-dim); }
    .diagnosis { font-size: 13px; font-weight: 600; color: var(--trust-700); margin-bottom: 4px; }
    .notes { font-size: 14px; color: var(--ink-soft); }
    .by { font-size: 12px; color: var(--ink-dim); margin-top: 8px; }
    .facts { display: grid; gap: 12px; margin: 0; }
    .facts div { display: flex; justify-content: space-between; gap: 14px; }
    .facts dt { color: var(--ink-soft); font-size: 13px; }
    .facts dd { margin: 0; font-weight: 600; font-size: 13px; }
    .side { display: flex; flex-direction: column; gap: 12px; }
    .side-title { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em; color: var(--ink-dim); margin-bottom: 10px; }
    .vitals { background: var(--trust-50); border-color: var(--trust-100); }
    .vitals dl, .card dl { margin: 0; display: flex; flex-direction: column; gap: 8px; }
    .vitals div { display: flex; justify-content: space-between; font-size: 13px; }
    .vitals dt { color: var(--ink-soft); }
    .vitals dd { margin: 0; font-weight: 600; }
    .meds { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 8px; font-size: 13px; }
    .rx-items { margin: 6px 0; padding-left: 18px; font-size: 14px; display: flex; flex-direction: column; gap: 4px; }
    .rx-foot { display: flex; justify-content: space-between; align-items: center; }
    .note { font-size: 11px; margin-top: 6px; }
    .dim { color: var(--ink-dim); }
    .overlay { position: fixed; inset: 0; background: rgb(15 23 42 / 0.4); display: grid; place-items: center; z-index: 60; padding: 16px; overflow-y: auto; }
    .modal { width: 100%; max-width: 560px; max-height: 90vh; overflow-y: auto; }
    .modal-actions { display: flex; justify-content: flex-end; gap: 10px; margin-top: 12px; }
    .vit-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(110px, 1fr)); gap: 0 10px; }
    .rx-row { display: grid; grid-template-columns: 2fr 1fr 1.4fr 0.7fr auto; gap: 0 10px; align-items: end; }
    .rx-row .rm { margin-bottom: 14px; }
    @media (max-width: 640px) { .rx-row { grid-template-columns: 1fr 1fr; } }
    .error { color: var(--rose-600); font-size: 13px; font-weight: 600; margin: 6px 0; padding-left: 18px; }
    .error li { margin: 2px 0; }
  `
})
export class PatientDetailComponent {
  protected readonly lang = inject(LanguageService);
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly id = input.required<string>();

  protected readonly state = signal<State>('loading');
  protected readonly tab = signal<Tab>('overview');
  protected readonly patient = signal<PatientDetailDto | null>(null);
  protected readonly records = signal<RecordEntryDto[]>([]);
  protected readonly prescriptions = signal<PrescriptionDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly recordFormOpen = signal(false);
  protected readonly rxFormOpen = signal(false);

  protected rec = emptyRecord();
  protected rxItems: Array<{ drugName: string; dose: string; frequency: string; durationDays: number | null }> = [emptyRxItem()];

  protected readonly canSeeClinical = computed(() => this.auth.role() !== 'Admin');

  protected readonly initials = computed(() =>
    (this.patient()?.fullName ?? '?').split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase());

  protected readonly age = computed(() => {
    const dob = this.patient()?.dateOfBirth;
    return dob ? Math.floor((Date.now() - new Date(dob).getTime()) / (365.25 * 86_400_000)) : 0;
  });

  protected readonly latestVitals = computed(() => {
    const withVitals = this.records().find(r =>
      r.vitals.bpSystolic || r.vitals.heartRate || r.vitals.weightKg || r.vitals.spO2);
    return withVitals?.vitals ?? null;
  });

  protected readonly activeMedication = computed(() =>
    this.prescriptions()
      .filter(rx => rx.status === 'Signed')
      .flatMap(rx => rx.items)
      .slice(0, 5));

  constructor() {
    queueMicrotask(() => this.load());
  }

  protected rxValid(): boolean {
    return this.rxItems.every(i => i.drugName.trim() && i.dose.trim() && i.frequency.trim());
  }

  protected addRxItem(): void {
    this.rxItems.push(emptyRxItem());
  }

  protected load(): void {
    this.state.set('loading');
    this.api.getPatient(this.id()).subscribe({
      next: patient => {
        this.patient.set(patient);
        this.state.set('ready');
        if (this.canSeeClinical()) this.loadClinical();
        if (this.auth.role() === 'Doctor' || this.auth.role() === 'Patient') this.tab.set('history');
      },
      error: e => this.state.set(e?.status === 403 ? 'forbidden' : 'error')
    });
  }

  private loadClinical(): void {
    this.api.getRecords(this.id()).subscribe({
      next: list => this.records.set(list),
      error: () => { /* clinical tabs degrade to empty; header still useful */ }
    });
    this.api.getPrescriptions(this.id()).subscribe({
      next: list => this.prescriptions.set(list),
      error: () => { /* same */ }
    });
  }

  protected saveRecord(): void {
    this.busy.set(true);
    this.errors.set([]);
    const vitals = {
      bpSystolic: this.rec.bpSystolic, bpDiastolic: this.rec.bpDiastolic,
      heartRate: this.rec.heartRate, weightKg: this.rec.weightKg, spO2: this.rec.spO2
    };
    const hasVitals = Object.values(vitals).some(v => v !== null);

    this.api.createRecord(this.id(), {
      title: this.rec.title.trim(),
      notes: this.rec.notes.trim(),
      diagnosis: this.rec.diagnosis.trim() || undefined,
      vitals: hasVitals ? vitals : undefined
    }).subscribe({
      next: () => {
        this.busy.set(false);
        this.recordFormOpen.set(false);
        this.rec = emptyRecord();
        this.loadClinical();
        this.tab.set('history');
      },
      error: e => {
        this.busy.set(false);
        this.errors.set(apiErrorMessages(e, this.lang.t().recordForm.errorFallback));
      }
    });
  }

  protected saveRx(): void {
    const latest = this.records()[0];
    if (!latest) return;
    this.busy.set(true);
    this.errors.set([]);

    const items: PrescriptionItemDto[] = this.rxItems.map(i => ({
      drugName: i.drugName.trim(), dose: i.dose.trim(), frequency: i.frequency.trim(),
      durationDays: i.durationDays, instructions: null
    }));

    this.api.createPrescription(this.id(), { medicalRecordEntryId: latest.id, items }).subscribe({
      next: () => {
        this.busy.set(false);
        this.rxFormOpen.set(false);
        this.rxItems = [emptyRxItem()];
        this.loadClinical();
        this.tab.set('prescriptions');
      },
      error: e => {
        this.busy.set(false);
        this.errors.set(apiErrorMessages(e, this.lang.t().rxForm.errorFallback));
      }
    });
  }

  protected sign(rx: PrescriptionDto): void {
    this.busy.set(true);
    this.api.signPrescription(rx.id).subscribe({
      next: () => { this.busy.set(false); this.loadClinical(); },
      error: () => this.busy.set(false)
    });
  }
}

function emptyRecord() {
  return {
    title: '', notes: '', diagnosis: '',
    bpSystolic: null as number | null, bpDiastolic: null as number | null,
    heartRate: null as number | null, weightKg: null as number | null, spO2: null as number | null
  };
}

function emptyRxItem() {
  return { drugName: '', dose: '', frequency: '', durationDays: null as number | null };
}
