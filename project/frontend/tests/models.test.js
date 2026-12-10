import { Book } from '@assets/js/Book.js';
import { Buyer } from '@assets/js/Buyer.js';
import { Seller } from '@assets/js/Seller.js';

describe('modelos del frontend', () => {
  test('Book asigna todos los campos del constructor en orden', () => {
    const args = ['url', 1, 'n', 'sub', 'ser', 'aut', 'es', 'pub', 'tapa', 'fisico', 'v1', 20, 15, ['a'], 300, '2020-01-01', 25, 'desc', { _email: 's@x' }];
    const b = new Book(...args);
    const keys = ['_urlImg', '_id', '_nameBook', '_subtitle', '_series', '_author', '_language', '_publisher', '_bookCover', '_typeBook', '_bookVolume', '_bookHeight', '_bookWidth', '_categoryList', '_numPages', '_publishYear', '_cost', '_description', '_seller'];
    keys.forEach((k, i) => expect(b[k]).toEqual(args[i]));
  });

  test('Buyer asigna todos los campos', () => {
    const b = new Buyer('a@b.c', 'Ana', 'Perez', 20, 'pw', []);
    expect(b).toEqual({ _email: 'a@b.c', _firstName: 'Ana', _lastName: 'Perez', _age: 20, _password: 'pw', _purchaseHistory: [] });
  });

  test('Seller asigna todos los campos', () => {
    const s = new Seller('a@b.c', 'Ana', 'Perez', 20, 'pw', 'Banesco', 7, '0414', [1], [5], []);
    expect(s._email).toBe('a@b.c');
    expect(s._id).toBe(7);
    expect(s._bankName).toBe('Banesco');
    expect(s._phoneNumber).toBe('0414');
    expect(s._catalog).toEqual([1]);
    expect(s._ratings).toEqual([5]);
    expect(s._salesHistory).toEqual([]);
  });
});
