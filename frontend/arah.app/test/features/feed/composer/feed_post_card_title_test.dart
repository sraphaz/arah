import 'package:arah_app/features/feed/presentation/composer/post_draft.dart';
import 'package:arah_app/features/feed/presentation/widgets/feed_post_card.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app(Widget child) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(body: SingleChildScrollView(child: child)),
    );

void main() {
  const caption = 'Hoje fundamos o Território de Socorro no Arah! Assembleia sábado, 20/12, às 10h, na Praça da Matriz.';

  testWidgets('sem título escrito, o card mostra só a legenda (não repete o começo)', (tester) async {
    await tester.pumpWidget(_app(FeedPostCard(
      title: titleFromCaption(caption),
      content: caption,
      authorName: 'Raphael',
    )));
    await tester.pump();

    expect(find.text(caption), findsOneWidget);
    expect(find.text(titleFromCaption(caption)), findsNothing);
  });

  testWidgets('título escrito pela pessoa aparece acima da legenda', (tester) async {
    await tester.pumpWidget(_app(const FeedPostCard(
      title: 'Fundação de Socorro',
      content: caption,
      authorName: 'Raphael',
    )));
    await tester.pump();

    expect(find.text('Fundação de Socorro'), findsOneWidget);
    expect(find.text(caption), findsOneWidget);
  });
}
