import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SideMenuComponent } from './side-menu';

describe('SideMenuComponent', () => {
  let component: SideMenuComponent;
  let fixture: ComponentFixture<SideMenuComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SideMenuComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(SideMenuComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('title', 'Típus');
    fixture.componentRef.setInput('items', [
      {
        label: 'Összes eszköz',
        key: null,
        route: '/asset-list',
        queryParams: { type: null },
      },
    ]);

    fixture.detectChanges();
  });

  it('létrejön', () => {
    expect(component).toBeTruthy();
  });

  it('összecsukja és kinyitja a menüpontokat', () => {
    const button: HTMLButtonElement =
      fixture.nativeElement.querySelector('button[aria-expanded]');

    expect(fixture.nativeElement.querySelectorAll('input[type="checkbox"]').length).toBe(1);
    expect(button.getAttribute('aria-expanded')).toBe('true');

    button.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('input[type="checkbox"]').length).toBe(0);
    expect(button.getAttribute('aria-expanded')).toBe('false');

    button.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('input[type="checkbox"]').length).toBe(1);
    expect(button.getAttribute('aria-expanded')).toBe('true');
  });
});