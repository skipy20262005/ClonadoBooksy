jest.mock('axios', () => {
  const instance = { get: jest.fn(), post: jest.fn(), patch: jest.fn(), delete: jest.fn() };
  return { __esModule: true, default: { get: jest.fn(), post: jest.fn(), delete: jest.fn(), create: jest.fn(() => instance) }, __instance: instance };
});

import axios, { __instance as api } from 'axios';
import { getBookList, postBook, editBook, deleteBook } from '@/services/Libro/bookService.js';
import { registrarComprador, loginComprador, loadBuyer, eliminarComprador } from '@/services/Perfil/buyerService.js';
import { registrarVendedor, loginVendedor, consultarVendedor, updateVendedor } from '@/services/Perfil/sellerService.js';
import { registrarVenta, listarVentas, softDeleteVenta, eliminarVenta } from '@/services/Venta/salesService.js';

beforeEach(() => {
  jest.clearAllMocks();
  jest.spyOn(console, 'error').mockImplementation(() => {});
  jest.spyOn(console, 'log').mockImplementation(() => {});
});

describe('bookService', () => {
  test('getBookList mapea la respuesta a instancias de Book', async () => {
    axios.get.mockResolvedValue({ data: [{ _id: 1, _nameBook: 'A', _cost: 5, _seller: { _email: 's' } }] });
    const books = await getBookList();
    expect(axios.get).toHaveBeenCalledWith('http://localhost:5000/api/books');
    expect(books).toHaveLength(1);
    expect(books[0]._id).toBe(1);
    expect(books[0]._nameBook).toBe('A');
  });

  test('getBookList propaga el error', async () => {
    axios.get.mockRejectedValue(new Error('caido'));
    await expect(getBookList()).rejects.toThrow('caido');
  });

  test('postBook y editBook envian JSON a su endpoint', async () => {
    axios.post.mockResolvedValue({ status: 201 });
    await postBook({ a: 1 });
    expect(axios.post).toHaveBeenLastCalledWith('http://localhost:5000/api/books', { a: 1 }, { headers: { 'Content-Type': 'application/json' } });
    await editBook({ b: 2 });
    expect(axios.post).toHaveBeenLastCalledWith('http://localhost:5000/api/books/edit', { b: 2 }, { headers: { 'Content-Type': 'application/json' } });
  });

  test('postBook y editBook propagan el error (con y sin response)', async () => {
    axios.post.mockRejectedValueOnce({ response: { data: 'mal' }, message: 'm' });
    await expect(postBook({})).rejects.toBeDefined();
    axios.post.mockRejectedValueOnce(new Error('sin response'));
    await expect(editBook({})).rejects.toThrow('sin response');
  });

  test('deleteBook devuelve los datos o null si falla', async () => {
    axios.delete.mockResolvedValueOnce({ data: { message: 'ok' } });
    expect(await deleteBook(5)).toEqual({ message: 'ok' });
    expect(axios.delete).toHaveBeenCalledWith('http://localhost:5000/api/books/delete', { params: { id: 5 } });
    axios.delete.mockRejectedValueOnce(new Error('x'));
    expect(await deleteBook(5)).toBeNull();
  });
});

describe('buyerService', () => {
  test('registrarComprador devuelve data y propaga error', async () => {
    axios.post.mockResolvedValueOnce({ data: { ok: 1 } });
    expect(await registrarComprador({ e: 1 })).toEqual({ ok: 1 });
    expect(axios.post).toHaveBeenCalledWith('http://localhost:5000/api/buyer/register', { e: 1 });
    axios.post.mockRejectedValueOnce(new Error('dup'));
    await expect(registrarComprador({})).rejects.toThrow('dup');
  });

  test('loginComprador devuelve la respuesta completa y propaga error', async () => {
    const res = { data: { success: true } };
    axios.post.mockResolvedValueOnce(res);
    expect(await loginComprador({})).toBe(res);
    axios.post.mockRejectedValueOnce(new Error('401'));
    await expect(loginComprador({})).rejects.toThrow('401');
  });

  test('loadBuyer construye un Buyer', async () => {
    axios.get.mockResolvedValueOnce({ data: { _email: 'a@b', _firstName: 'A', _lastName: 'B', _age: 3, _password: 'p', _purchaseHistory: [] } });
    const b = await loadBuyer('a@b');
    expect(axios.get).toHaveBeenCalledWith('http://localhost:5000/api/buyer/getByEmail', { params: { email: 'a@b' } });
    expect(b._email).toBe('a@b');
    axios.get.mockRejectedValueOnce(new Error('404'));
    await expect(loadBuyer('x')).rejects.toThrow('404');
  });

  test('eliminarComprador devuelve data o lanza con el mensaje del backend', async () => {
    axios.delete.mockResolvedValueOnce({ data: { success: true } });
    expect(await eliminarComprador('a@b')).toEqual({ success: true });
    axios.delete.mockRejectedValueOnce({ message: 'm', response: { data: { error: 'detalle' } } });
    await expect(eliminarComprador('a@b')).rejects.toThrow('detalle');
    axios.delete.mockRejectedValueOnce({ message: 'solo mensaje' });
    await expect(eliminarComprador('a@b')).rejects.toThrow('solo mensaje');
  });
});

describe('sellerService', () => {
  test('registrarVendedor devuelve data y propaga error', async () => {
    axios.post.mockResolvedValueOnce({ data: { id: 1 } });
    expect(await registrarVendedor({})).toEqual({ id: 1 });
    axios.post.mockRejectedValueOnce(new Error('dup'));
    await expect(registrarVendedor({})).rejects.toThrow('dup');
  });

  test('loginVendedor hace POST a /login', async () => {
    axios.post.mockResolvedValueOnce({ data: 1 });
    await loginVendedor({ u: 1 });
    expect(axios.post).toHaveBeenCalledWith('http://localhost:5000/api/seller/login', { u: 1 });
  });

  test('consultarVendedor devuelve data o null', async () => {
    axios.get.mockResolvedValueOnce({ data: { _email: 's' } });
    expect(await consultarVendedor('s')).toEqual({ _email: 's' });
    axios.get.mockRejectedValueOnce({ response: { status: 404 }, message: 'x' });
    expect(await consultarVendedor('s')).toBeNull();
  });

  test('updateVendedor envia POST y devuelve null si falla', async () => {
    axios.post.mockResolvedValueOnce({ data: {} });
    await updateVendedor({ a: 1 });
    expect(axios.post).toHaveBeenCalledWith('http://localhost:5000/api/seller/edit', { a: 1 });
    axios.post.mockRejectedValueOnce(new Error('x'));
    expect(await updateVendedor({})).toBeNull();
  });
});

describe('salesService', () => {
  test('registrarVenta normaliza la respuesta', async () => {
    api.post.mockResolvedValue({ data: { codigoDeCompra: 3, montoTotal: 9, libroId: 4 } });
    const v = await registrarVenta({ LibroId: 4 });
    expect(api.post).toHaveBeenCalledWith('/ventas', { LibroId: 4 });
    expect(v).toEqual({ CodigoDeCompra: 3, FechaDeVenta: '', MontoTotal: 9, LibroId: 4, CompradorId: 0, VendedorId: 0, IsDeleted: false });
  });

  test('listarVentas normaliza cada venta y tolera respuestas no-array', async () => {
    api.get.mockResolvedValueOnce({ data: [{ CodigoDeCompra: 1, IsDeleted: true }, { codigo: 2 }] });
    const list = await listarVentas();
    expect(list.map(v => v.CodigoDeCompra)).toEqual([1, 2]);
    expect(list[0].IsDeleted).toBe(true);
    api.get.mockResolvedValueOnce({ data: null });
    expect(await listarVentas()).toEqual([]);
  });

  test('softDeleteVenta y eliminarVenta llaman a su endpoint', async () => {
    api.patch.mockResolvedValue({});
    api.delete.mockResolvedValue({});
    await softDeleteVenta(7);
    expect(api.patch).toHaveBeenCalledWith('/ventas/7/soft-delete');
    await eliminarVenta(7);
    expect(api.delete).toHaveBeenCalledWith('/ventas/7/hard');
  });
});
