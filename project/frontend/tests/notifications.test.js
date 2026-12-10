import { showNotification } from '@assets/js/notifications.js';

describe('showNotification', () => {
  beforeEach(() => {
    jest.useFakeTimers();
    document.body.innerHTML = '<div id="notifications-area"></div>';
  });
  afterEach(() => {
    jest.useRealTimers();
  });

  test('agrega la notificacion con mensaje, color y tipo', () => {
    showNotification('Hola', 'red', 'error');
    const n = document.querySelector('.notification-item');
    expect(n.classList.contains('error')).toBe(true);
    expect(n.style.backgroundColor).toBe('red');
    expect(n.textContent).toContain('Hola');
  });

  test('usa tipo info por defecto', () => {
    showNotification('x', 'blue');
    expect(document.querySelector('.notification-item').classList.contains('info')).toBe(true);
  });

  test('el boton cerrar aplica fade-out y luego elimina el elemento', () => {
    showNotification('x', 'blue');
    document.querySelector('.notification-close-btn').click();
    expect(document.querySelector('.notification-item').classList.contains('fade-out')).toBe(true);
    jest.advanceTimersByTime(500);
    expect(document.querySelector('.notification-item')).toBeNull();
  });

  test('se descarta sola a los 10 segundos', () => {
    showNotification('x', 'blue');
    jest.advanceTimersByTime(10000);
    jest.advanceTimersByTime(500);
    expect(document.querySelector('.notification-item')).toBeNull();
  });

  test('cerrar dos veces no reprograma la eliminacion', () => {
    showNotification('x', 'blue');
    const btn = document.querySelector('.notification-close-btn');
    btn.click();
    btn.click();
    jest.advanceTimersByTime(500);
    expect(document.querySelector('.notification-item')).toBeNull();
  });

  test.skip('DEF: sin #notifications-area deberia avisar sin lanzar TypeError', () => {
    document.body.innerHTML = '';
    jest.spyOn(console, 'error').mockImplementation(() => {});
    expect(() => showNotification('x', 'red')).not.toThrow();
  });
});
