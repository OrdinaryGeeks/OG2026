// Cross-platform contract tests for the GrillCook mobile app.
//
// These don't talk to the backend or to JavaScript directly — but each test
// documents an invariant the React types/models.ts and the backend DTOs
// also satisfy. If a test here fails, something has drifted across the
// three platforms.

import 'package:flutter_test/flutter_test.dart';
import 'package:grillcook/models/models.dart';
import 'package:grillcook/models/format.dart';

void main() {
  group('CookingMethod wire format', () {
    test('hyphenated wire values round-trip', () {
      for (final m in CookingMethod.values) {
        expect(cookingMethodFromWire(cookingMethodToWire(m)), m);
      }
    });
    test('unknown wire string maps to other', () {
      expect(cookingMethodFromWire('not-a-method'), CookingMethod.other);
      expect(cookingMethodFromWire(null),           CookingMethod.other);
    });
    test('compound methods use hyphens, not camelCase', () {
      // Important: the wire form is "slow-cooker", NOT "slowCooker".
      // Matches React's COOKING_METHODS array exactly.
      expect(cookingMethodToWire(CookingMethod.slowCooker),     'slow-cooker');
      expect(cookingMethodToWire(CookingMethod.pressureCooker), 'pressure-cooker');
      expect(cookingMethodToWire(CookingMethod.airFryer),       'air-fryer');
      expect(cookingMethodToWire(CookingMethod.sousVide),       'sous-vide');
    });
  });

  group('KnowledgeEntry JSON shape', () {
    test('round-trips through JSON', () {
      final original = KnowledgeEntry(
        id:              'abc',
        food:            'Chicken',
        cut:             'Breast, boneless',
        method:          CookingMethod.grill,
        tempF:           450,
        timeMinutes:     6,
        timeUnit:        'per side',
        internalTargetF: 165,
        notes:           'Pound to even thickness.',
        source:          KnowledgeSource.user,
        createdAt:       DateTime.utc(2026, 5, 25, 12, 0),
        updatedAt:       DateTime.utc(2026, 5, 25, 12, 0),
      );
      final back = KnowledgeEntry.fromJson(original.toJson());
      expect(back.id,              original.id);
      expect(back.food,            original.food);
      expect(back.cut,             original.cut);
      expect(back.method,          original.method);
      expect(back.tempF,           original.tempF);
      expect(back.timeMinutes,     original.timeMinutes);
      expect(back.timeUnit,        original.timeUnit);
      expect(back.internalTargetF, original.internalTargetF);
      expect(back.notes,           original.notes);
      expect(back.source,          original.source);
    });

    test('source string matches backend wire ("system" / "user")', () {
      final e = KnowledgeEntry.fromJson({
        'id': 'x', 'food': 'Egg', 'method': 'pot',
        'source': 'system',
        'createdAt': '2026-01-01T00:00:00Z',
        'updatedAt': '2026-01-01T00:00:00Z',
      });
      expect(e.source, KnowledgeSource.system);
    });
  });

  group('CookSession JSON shape', () {
    test('active session deserializes with endedAt null', () {
      final s = CookSession.fromJson({
        'id': 'sess1',
        'food': 'Steak',
        'method': 'grill',
        'targetTimeMinutes': 8,
        'targetTempF': 500,
        'startedAt': '2026-05-25T18:00:00Z',
        'endedAt': null,
      });
      expect(s.isActive,         true);
      expect(s.targetTimeMinutes, 8);
      expect(s.targetTempF,       500);
    });

    test('completed session deserializes endedAt + actuals', () {
      final s = CookSession.fromJson({
        'id': 'sess2',
        'food': 'Steak',
        'method': 'grill',
        'targetTimeMinutes': 8,
        'actualTimeMinutes': 9,
        'startedAt': '2026-05-25T18:00:00Z',
        'endedAt':   '2026-05-25T18:09:00Z',
      });
      expect(s.isActive,           false);
      expect(s.actualTimeMinutes,  9);
      expect(s.endedAt,            isNotNull);
    });
  });

  group('StartCookSessionRequest only sends populated fields', () {
    test('omits nulls', () {
      final req = StartCookSessionRequest(
        food: 'Chicken',
        method: CookingMethod.grill,
      );
      final j = req.toJson();
      expect(j.containsKey('food'), true);
      expect(j.containsKey('method'), true);
      // Optional fields should not appear in the JSON when null.
      expect(j.containsKey('targetTimeMinutes'), false);
      expect(j.containsKey('notes'), false);
      expect(j.containsKey('cut'), false);
    });

    test('includes optional fields when set', () {
      final req = StartCookSessionRequest(
        food: 'Chicken',
        method: CookingMethod.grill,
        targetTimeMinutes: 12,
        notes: 'Try a higher heat this time',
      );
      final j = req.toJson();
      expect(j['targetTimeMinutes'], 12);
      expect(j['notes'], 'Try a higher heat this time');
    });
  });

  group('format helpers', () {
    test('fmtTemp', () {
      expect(fmtTemp(null), '—');
      expect(fmtTemp(165),  '165°F');
    });
    test('fmtMinutes', () {
      expect(fmtMinutes(null), '—');
      expect(fmtMinutes(45),   '45 min');
      expect(fmtMinutes(60),   '1h');
      expect(fmtMinutes(75),   '1h 15min');
    });
    test('fmtClock', () {
      expect(fmtClock(0),     '0:00');
      expect(fmtClock(59),    '0:59');
      expect(fmtClock(60),    '1:00');
      expect(fmtClock(125),   '2:05');
      expect(fmtClock(3600),  '1:00:00');
      expect(fmtClock(3725),  '1:02:05');
    });
  });
}
