import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'package:eautoshop_mobile/providers/auth_provider.dart';
import 'package:eautoshop_mobile/screens/home_screen.dart';
import 'package:eautoshop_mobile/screens/login_screen.dart';

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<AuthProvider>(
      builder: (context, authProvider, child) {
        return MaterialApp(
          key: ValueKey(authProvider.isLoggedIn),
          title: 'eAutoShop',
          debugShowCheckedModeBanner: false,
          theme: ThemeData(
            useMaterial3: true,
            colorScheme: ColorScheme.fromSeed(
              seedColor: Colors.blue,
              brightness: Brightness.light,
            ),
          ),
          home: authProvider.isLoggedIn
              ? const HomeScreen()
              : _LoginPage(expired: authProvider.sessionExpired),
        );
      },
    );
  }
}

class _LoginPage extends StatefulWidget {
  const _LoginPage({required this.expired});

  final bool expired;

  @override
  State<_LoginPage> createState() => _LoginPageState();
}

class _LoginPageState extends State<_LoginPage> {
  @override
  void initState() {
    super.initState();
    if (widget.expired) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Vaša sesija je istekla. Prijavite se ponovo.'),
          ),
        );
      });
    }
  }

  @override
  Widget build(BuildContext context) => const LoginScreen();
}
