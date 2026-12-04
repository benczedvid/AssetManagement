import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { StoreApiService } from '../data-access/store-api';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CreateStoreRequest } from '../data-access/models/create-store-request';
import { COUNTRY_CODES, PUBLIC_SPACES, COUNTRY_CODE_LABELS, CountryCode, PublicSpace, PUBLIC_SPACE_LABELS } from '../../../shared/models/address-model';

@Component({
  selector: 'app-store-create',
  imports: [RouterLink, ReactiveFormsModule],
  templateUrl: './store-create.html',
  styleUrl: './store-create.css',
})
export class StoreCreate implements OnInit {
  private readonly storeApiService = inject(StoreApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  /** Set when an existing store is edited (route stores/:id/edit). */
  readonly storeId = signal<string | null>(null);
  readonly isEditMode = computed(() => this.storeId() !== null);
  readonly isLoading = signal(false);
  readonly cancelLink = computed(() => this.storeId() ? ['/stores', this.storeId()!] : ['/stores']);

  readonly isSaving = signal(false);
  readonly saveError = signal<string | null>(null);

  readonly countryCodes = COUNTRY_CODES;
  readonly publicSpaces = PUBLIC_SPACES;
  readonly publicSpaceLabels = PUBLIC_SPACE_LABELS;
  readonly countryCodeLabels = COUNTRY_CODE_LABELS;
  readonly form = new FormGroup({
    storeNumber: new FormControl('',
      {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(5)]
    }),
    name: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(200)]
      }),
    countryCode: new FormControl<CountryCode>('Unknown',
      {
        nonNullable: true,
        validators: [Validators.required]
      }),
    postalCode: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(10)]
      }),
    city: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(200)]
      }),
    street: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(200)]
      }),
    publicSpace: new FormControl<PublicSpace>('Unknown',
      {
        nonNullable: true,
        validators: [Validators.required]
      }),
    houseNumber: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(10)]
      })
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');

    if (!id) {
      return;
    }

    this.storeId.set(id);
    this.form.controls.storeNumber.disable();
    this.isLoading.set(true);

    this.storeApiService.getById(id).subscribe({
      next: store => {
        this.form.patchValue({
          storeNumber: store.storeNumber,
          name: store.name,
          countryCode: store.address.countryCode,
          postalCode: store.address.postalCode,
          city: store.address.city,
          street: store.address.street,
          publicSpace: store.address.publicSpace,
          houseNumber: store.address.houseNumber,
        });
        this.isLoading.set(false);
      },
      error: error => {
        console.error("Az áruház betöltése sikertelen.", error);
        this.saveError.set("Az áruház adatai nem tölthetőek be.");
        this.isLoading.set(false);
      }
    });
  }

  save(): void {
    if (this.form.invalid || this.isSaving() || this.isLoading()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();

    const request: CreateStoreRequest = {
      storeNumber: value.storeNumber,
      name: value.name,
      address: {
      countryCode: value.countryCode,
      postalCode: value.postalCode,
      city: value.city,
      street: value.street,
      publicSpace: value.publicSpace,
      houseNumber: value.houseNumber
      }
    };

    this.isSaving.set(true);
    this.saveError.set(null);

    const storeId = this.storeId();

    if (storeId) {
      this.storeApiService.update(storeId, { name: request.name, address: request.address }).subscribe({
        next: () => {
          this.isSaving.set(false);
          void this.router.navigate(["/stores", storeId]);
        },
        error: error => {
          console.error("Az áruház módosítása sikertelen.", error);
          this.saveError.set("Az áruházat nem sikerült módosítani.");
          this.isSaving.set(false);
        }
      });

      return;
    }

    this.storeApiService.create(request).subscribe({
      next: () => {
        this.isSaving.set(false);

        void this.router.navigate(["/stores"]);
      },
      error: error => {
        console.error("Az áruház létrehozása sikertelen.", error);
        this.saveError.set("Az áruházat nem sikerült létrehozni.");
        this.isSaving.set(false);
      }
    })
  }
}
