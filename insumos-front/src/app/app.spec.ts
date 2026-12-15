import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { AppComponent } from './app';
import { appConfig } from './app.config';

describe('AppComponent', () => {
  it('mostra o topo e a tela de insumos', () => {
    TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });

    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const tela = fixture.nativeElement as HTMLElement;

    expect(tela.querySelector('.topo')?.textContent).toContain('Ordens de Produção');
    expect(tela.querySelector('h1')?.textContent).toContain('Insumos');

    TestBed.inject(HttpTestingController).expectOne((r) => r.url.endsWith('/insumos'));
  });
});
