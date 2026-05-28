// Cross-platform contract tests for the Budget mobile app.
//
// These don't cross the language boundary themselves — but each assertion
// documents an invariant the React `sync/crypto.ts` and `lib/state-transfer.ts`
// also satisfy. Treat any failure here as a sign of cross-platform drift.

import 'dart:convert';
import 'dart:typed_data';
import 'package:flutter_test/flutter_test.dart';
import 'package:budget/sync/crypto.dart';
import 'package:budget/sync/state_transfer.dart';
import 'package:budget/models/models.dart';

void main() {
  group('crypto', () {
    test('round-trips a plaintext through the same password', () async {
      const plaintext = 'hello world — including unicode ✓';
      const password = 'correct horse battery staple';
      final blob = await encryptWithPassword(plaintext, password);
      final recovered = await decryptWithPassword(blob, password);
      expect(recovered, plaintext);
    });

    test('blob layout is [16-byte salt][12-byte nonce][ciphertext+16-byte tag]', () async {
      const plaintext = 'x'; // 1 byte UTF-8 → 1 byte ciphertext + 16 byte tag
      final blob = await encryptWithPassword(plaintext, 'pw');
      // 16 (salt) + 12 (nonce) + 1 (ct) + 16 (tag) = 45
      expect(blob.length, 16 + 12 + 1 + 16);
    });

    test('wrong password throws FormatException', () async {
      final blob = await encryptWithPassword('secret', 'right-password');
      expect(() => decryptWithPassword(blob, 'wrong-password'),
        throwsA(isA<FormatException>()));
    });

    test('tampered ciphertext throws FormatException', () async {
      final blob = await encryptWithPassword('secret', 'pw');
      // Flip a bit in the ciphertext region
      final mutable = Uint8List.fromList(blob);
      mutable[40] = mutable[40] ^ 0x01;
      expect(() => decryptWithPassword(mutable, 'pw'),
        throwsA(isA<FormatException>()));
    });

    test('empty password is rejected', () {
      expect(() => encryptWithPassword('x', ''), throwsA(isA<ArgumentError>()));
    });
  });

  group('state_transfer', () {
    test('AppStateSnapshot round-trips through JSON', () {
      final snap = AppStateSnapshot(
        version: 1,
        exported: '2026-05-25T20:30:00.000Z',
        data: {
          kIncomes: [{'id': 'a', 'name': 'salary', 'amount': 5000, 'period': 'monthly'}],
          kGoal:    1000,
        },
      );
      final s = snap.toJsonString();
      final back = AppStateSnapshot.fromJsonString(s);
      expect(back.version, 1);
      expect(back.exported, snap.exported);
      expect((back.data[kIncomes] as List).first, isA<Map>());
    });

    test('rejects wrong version', () {
      expect(() => AppStateSnapshot.fromJsonString('{"version":2,"exported":"x","data":{}}'),
        throwsA(isA<FormatException>()));
    });
  });

  group('models JSON shape', () {
    test('Income survives JSON round-trip', () {
      final i = Income(id: 'x', name: 'salary', amount: 5000, period: Period.biweekly);
      final back = Income.fromJson(i.toJson());
      expect(back.id,     i.id);
      expect(back.name,   i.name);
      expect(back.amount, i.amount);
      expect(back.period, i.period);
    });

    test('Bill emits dueDay and startDate only when set', () {
      final b1 = Bill(id: 'x', name: 'rent', amount: 1200, interestRate: 0, balance: 0,
                      frequency: Period.monthly);
      expect(b1.toJson().containsKey('dueDay'),    false);
      expect(b1.toJson().containsKey('startDate'), false);

      final b2 = Bill(id: 'y', name: 'car', amount: 350, interestRate: 6.5, balance: 12000,
                      frequency: Period.monthly, dueDay: 15);
      expect(b2.toJson()['dueDay'], 15);
    });

    test('Expense one-time frequency maps to "one-time"', () {
      final e = Expense(id: 'x', name: 'haircut', amount: 30,
                        type: ExpenseType.planned, frequency: ExpenseFrequency.oneTime,
                        dueDate: '2026-06-01');
      expect(e.toJson()['frequency'], 'one-time');
      expect(jsonEncode(e.toJson()).contains('"one-time"'), true);
    });
  });
}
