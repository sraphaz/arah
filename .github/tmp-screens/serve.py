import http.server, sys, functools, importlib.util
spec = importlib.util.spec_from_file_location('dwh', sys.argv[2]); m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
csp = m.CSP if sys.argv[3] == 'atual' else m.CSP.replace("connect-src 'self' https: wss:", "connect-src 'self' https: wss: blob: data:")
csp = csp.replace("connect-src 'self'", "connect-src 'self' http://localhost:5001")
print('CSP connect:', [p for p in csp.split('; ') if p.startswith('connect')], flush=True)
class H(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Content-Security-Policy', csp); super().end_headers()
    def log_message(self, *a): pass
http.server.ThreadingHTTPServer(('127.0.0.1', int(sys.argv[4])), functools.partial(H, directory=sys.argv[1])).serve_forever()
