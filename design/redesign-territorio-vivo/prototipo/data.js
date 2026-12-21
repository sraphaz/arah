// Dados fictícios para a demonstração. Socorro/SP e o Rio do Peixe são as únicas referências reais.
// `l` = nível mínimo do território em que o item aparece: 0 recém-fundado, 1 em desenvolvimento, 2 maduro.
window.D = (() => {
  const P = { // pessoas
    joana: { n: 'Joana Prado', i: 'JP', c: '#4F956F', h: 'joana.salto', role: 'Moradora' },
    assoc: { n: 'Amigos do Rio do Peixe', i: 'AR', c: '#2A6FDB', h: 'amigos.riodopeixe', role: 'Coletivo' },
    sitio: { n: 'Sítio Boa Vista', i: 'SB', c: '#C9962B', h: 'sitio.boavista', role: 'Produtor' },
    tiao: { n: 'Seu Tião', i: 'ST', c: '#8A6A3B', h: 'tiao.marceneiro', role: 'Morador' },
    luiza: { n: 'Luiza Campos', i: 'LC', c: '#B0577A', h: 'luiza.campos', role: 'Moradora' },
    conselho: { n: 'Conselho do Bairro do Salto', i: 'CS', c: '#377B57', h: 'conselho.salto', role: 'Conselho' },
    escola: { n: 'Escola Rural do Salto', i: 'ER', c: '#5B7FC7', h: 'escola.salto', role: 'Instituição' },
    marcos: { n: 'Marcos Lima', i: 'ML', c: '#6E8B3D', h: 'marcos.apicultor', role: 'Morador' },
    ana: { n: 'Ana Ribeiro', i: 'AR', c: '#2E7D5B', h: 'ana.ribeiro', role: 'Moradora' },
    rede: { n: 'Rede de Sementes Serra', i: 'RS', c: '#7C9A4A', h: 'rede.sementes', role: 'Coletivo' },
    dados: { n: 'Dados abertos', i: 'DA', c: '#4C6E7E', h: 'fonte.aberta', role: 'Fonte pública' },
  };
  const SC = [
    { id: 'novo', label: 'Recém-fundado', lvl: 0, members: 7, residents: 3, week: 4, projects: 0, resources: 3, offers: 1, desc: 'Poucos moradores, nenhum projeto ativo, poucos recursos cadastrados.' },
    { id: 'dev', label: 'Em desenvolvimento', lvl: 1, members: 184, residents: 61, week: 37, projects: 2, resources: 14, offers: 9, desc: 'Comunidade ativa, primeiras iniciativas, comércio local e projetos emergentes.' },
    { id: 'mad', label: 'Maduro', lvl: 2, members: 1290, residents: 512, week: 214, projects: 7, resources: 63, offers: 41, desc: 'Vários projetos, histórico de indicadores, cooperação e iniciativas regenerativas.' },
  ];

  // 16 variantes de publicação (kind) — cada uma ligada a uma entidade de domínio.
  const posts = [
    { id: 'obs1', l: 0, kind: 'observacao', who: 'joana', t: '2 h', title: 'Rio do Peixe mais turvo depois da chuva', text: 'Água barrenta na Ponte Velha e a margem cedendo onde não tem mata ciliar.', art: 'rio-turvo', likes: 41, com: 9, where: 'Ponte Velha · Rio do Peixe', obs: { tipo: 'Erosão de margem', conf: 3, rel: 'projeto' } },
    { id: 'proj1', l: 1, kind: 'projeto', who: 'assoc', t: '5 h', title: 'Mata ciliar do Rio do Peixe', text: 'Recompor 800 m de margem no trecho do Salto, com mudas nativas e cerca viva.', art: 'mudas', likes: 88, com: 21 },
    { id: 'ev1', l: 1, kind: 'evento', who: 'assoc', t: '6 h', title: 'Mutirão de plantio na margem', text: 'Sábado, 8h, na Ponte Velha. Café comunitário ao final.', art: 'mutirao', likes: 64, com: 12, ev: { d: '27', m: 'DEZ', h: 'sáb · 8h–12h', loc: 'Ponte Velha', going: 23, cap: 40 } },
    { id: 'post1', l: 0, kind: 'publicacao', who: 'luiza', t: '8 h', title: '', text: 'Alguém indica quem conserta bicicleta aqui perto? A corrente da minha soltou de novo.', likes: 6, com: 11 },
    { id: 'foto1', l: 0, kind: 'foto', who: 'marcos', t: '9 h', title: '', text: 'Primeira florada do ano no apiário. As abelhas jataí estão felizes.', art: 'flores', n: 4, likes: 132, com: 14 },
    { id: 'prod1', l: 1, kind: 'produto', who: 'sitio', t: '10 h', title: 'Queijo meia-cura do sítio', text: 'Leite de vaca a pasto, cura de 20 dias.', art: 'queijo', likes: 33, com: 4, price: 'R$ 38', unit: 'peça 500 g', stock: 6 },
    { id: 'off1', l: 0, kind: 'oferta', who: 'sitio', t: '12 h', title: 'Excedente de banana e mandioca', text: 'Colhemos mais do que conseguimos vender. Passe no sítio até domingo.', art: 'colheita', likes: 27, com: 6, off: 'Doação ou troca por mudas' },
    { id: 'dem1', l: 0, kind: 'demanda', who: 'escola', t: '1 d', title: 'Precisamos de livros infantis', text: 'A biblioteca da escola rural ficou vazia depois da reforma.', likes: 19, com: 8, need: { have: 34, goal: 120, unit: 'livros' } },
    { id: 'tr1', l: 1, kind: 'troca', who: 'luiza', t: '1 d', title: 'Troco muda de pitanga por ervas', text: 'Tenho 5 mudas de pitanga. Procuro alecrim, hortelã ou manjericão.', art: 'mudas2', likes: 12, com: 5, give: '5 mudas de pitanga', want: 'Ervas aromáticas' },
    { id: 'cc1', l: 1, kind: 'compra', who: 'conselho', t: '1 d', title: 'Compra coletiva de adubo orgânico', text: 'Com 30 sacos o frete sai pela metade.', likes: 22, com: 7, gb: { have: 21, goal: 30, price: 'R$ 24/saco', ends: '3 dias' } },
    { id: 'al1', l: 0, kind: 'alerta', who: 'dados', t: '1 d', title: 'Chuva forte prevista para sexta', text: 'Acumulado acima de 60 mm na bacia do Rio do Peixe. Atenção às margens e estradas de terra.', likes: 54, com: 3, al: { sev: 'Moderado', src: 'Fonte pública de meteorologia (fictícia)', until: 'até sáb 18h' } },
    { id: 'vt1', l: 1, kind: 'votacao', who: 'conselho', t: '2 d', title: 'Onde instalar o novo ponto de coleta?', text: 'Votação aberta para moradores até quinta.', likes: 40, com: 31, vt: { opts: [['Praça do Salto', 48], ['Escola rural', 31], ['Ponte Velha', 21]], votes: 117, ends: '4 dias' } },
    { id: 'coop1', l: 1, kind: 'cooperacao', who: 'tiao', t: '2 d', title: 'Ajudo a montar a cerca viva', text: 'Tenho ferramentas de marcenaria e tempo nas manhãs de sábado.', likes: 17, com: 2, coop: 'Mata ciliar do Rio do Peixe' },
    { id: 'rec1', l: 1, kind: 'recurso', who: 'tiao', t: '3 d', title: 'Empresto roçadeira e enxadas', text: 'Para mutirões do bairro. Devolver limpas, por favor.', art: 'ferramentas', likes: 25, com: 3, items: ['Roçadeira', '4 enxadas', 'Carrinho de mão'] },
    { id: 'kn1', l: 2, kind: 'conhecimento', who: 'rede', t: '4 d', title: 'Como escolher espécies para mata ciliar', text: 'Guia curto, feito com o que aprendemos nos últimos três plantios.', art: 'guia', likes: 76, com: 9, kn: { read: '4 min', saves: 58 } },
    { id: 'res1', l: 2, kind: 'resultado', who: 'assoc', t: '6 d', title: '1ª etapa concluída: 300 m de margem plantados', text: '42 voluntários, 1.150 mudas, sobrevivência de 87% após 90 dias.', art: 'margem-depois', artB: 'margem-antes', likes: 210, com: 38, res: [['Mudas', '1.150'], ['Pessoas', '42'], ['Sobrevivência', '87%']] },
  ];

  const projects = [
    { id: 'mata', l: 1, title: 'Mata ciliar do Rio do Peixe', who: 'assoc', area: 'Regeneração', art: 'mudas', near: '1,2 km', mine: true, pct: [0, 35, 62], people: [0, 18, 64],
      goal: 'Recompor 800 m de margem no trecho do Salto, reduzindo erosão e protegendo a água que abastece o bairro.',
      steps: [['Diagnóstico da margem', 'done'], ['Viveiro de mudas', 'done'], ['Plantio — trecho 1 (300 m)', 'now'], ['Cerca viva e manutenção', ''], ['Plantio — trecho 2', '']],
      needs: [['Mudas nativas', '120 de 400', 'potted_plant', 'gold'], ['Enxadas e cavadeiras', '6 de 10', 'handyman', 'alert'], ['Voluntários no sábado', '23 de 40', 'groups', 'event'], ['Transporte de mudas', '1 caminhonete', 'local_shipping', 'water']],
      budget: [['Mudas e insumos', 2400], ['Cerca e mourões', 1800], ['Café dos mutirões', 600]], raised: 3100 },
    { id: 'horta', l: 1, title: 'Horta da Escola Rural', who: 'escola', area: 'Alimentação', art: 'horta', near: '2,4 km', pct: [0, 20, 80], people: [0, 9, 26] },
    { id: 'sementes', l: 2, title: 'Casa de sementes crioulas', who: 'rede', area: 'Conhecimento', art: 'sementes', near: '3,1 km', pct: [0, 0, 45], people: [0, 0, 31] },
    { id: 'coleta', l: 2, title: 'Coleta seletiva do Salto', who: 'conselho', area: 'Cuidado', art: 'coleta', near: '0,8 km', pct: [0, 0, 70], people: [0, 0, 52] },
  ];

  const insights = [
    { id: 'agua', l: 0, area: 'Saúde ambiental', ic: 'water_drop', tone: 'water', title: 'A turbidez do Rio do Peixe sobe depois de chuva forte', fact: '3 observações de moradores em 10 dias', src: 'Observações no Ará + fonte pública de chuva (fictícia)', act: 'Ver observações', kind: 'spark', vals: [2, 2, 3, 2, 6, 7, 3, 2, 5, 8] },
    { id: 'mutirao', l: 1, area: 'Projetos', ic: 'park', tone: 'canopy', title: 'Faltam 17 pessoas para o mutirão de sábado', fact: '23 de 40 vagas preenchidas', src: 'Evento do projeto Mata ciliar', act: 'Participar', kind: 'bar', v: 23, max: 40 },
    { id: 'econ', l: 1, area: 'Economia local', ic: 'storefront', tone: 'gold', title: 'R$ 18,4 mil circularam entre vizinhos em 30 dias', fact: '+12% sobre o mês anterior', src: 'Pedidos pagos no Mercado e compras coletivas', act: 'Ver economia', kind: 'spark', vals: [9, 10, 11, 10, 12, 13, 14, 15, 16, 18] },
    { id: 'demand', l: 1, area: 'Necessidades', ic: 'volunteer_activism', tone: 'rose', title: 'O pedido mais repetido é transporte para a feira', fact: '6 pedidos parecidos neste mês', src: 'Demandas abertas no território', act: 'Ver pedidos', kind: 'bar', v: 6, max: 10 },
    { id: 'gov', l: 1, area: 'Governança', ic: 'how_to_vote', tone: 'violet', title: '38% dos moradores votaram na última decisão', fact: 'Meta comunitária: 50%', src: 'Votações encerradas', act: 'Ver votações', kind: 'bar', v: 38, max: 100 },
    { id: 'impact', l: 2, area: 'Impacto', ic: 'eco', tone: 'canopy', title: '1.150 mudas plantadas em 2026', fact: 'Sobrevivência média de 87% após 90 dias', src: 'Evidências registradas nos projetos', act: 'Ver evidências', kind: 'spark', vals: [0, 80, 120, 180, 260, 420, 600, 760, 940, 1150] },
  ];

  const resources = [
    { l: 0, n: 'Rio do Peixe', t: 'Rio', ic: 'water', tone: 'water', src: 'Dados abertos · validado por 2 moradores' },
    { l: 0, n: 'Nascente do Salto', t: 'Nascente', ic: 'water_drop', tone: 'water', src: 'Cadastrada por moradora' },
    { l: 0, n: 'Mirante da Serra', t: 'Lugar', ic: 'landscape', tone: 'canopy', src: 'Dados abertos · a validar' },
    { l: 1, n: 'Roçadeira do Seu Tião', t: 'Ferramenta', ic: 'handyman', tone: 'alert', src: 'Empréstimo' },
    { l: 1, n: 'Viveiro comunitário', t: 'Espaço', ic: 'potted_plant', tone: 'gold', src: '400 mudas' },
    { l: 2, n: 'Cozinha da associação', t: 'Espaço', ic: 'soup_kitchen', tone: 'rose', src: 'Agenda aberta' },
  ];

  const economy = [
    { l: 0, n: 'Excedente de banana', who: 'sitio', p: 'Troca', art: 'colheita' },
    { l: 1, n: 'Queijo meia-cura', who: 'sitio', p: 'R$ 38', art: 'queijo' },
    { l: 1, n: 'Mel de jataí', who: 'marcos', p: 'R$ 45', art: 'mel' },
    { l: 1, n: 'Conserto de bicicleta', who: 'tiao', p: 'Serviço', art: 'ferramentas' },
    { l: 2, n: 'Pão de fermentação natural', who: 'luiza', p: 'R$ 22', art: 'pao' },
  ];

  const memory = [
    { l: 0, y: '2026', t: 'Fundação do território no Ará', d: 'Primeiros 7 moradores e 3 lugares vindos de dados abertos.', ic: 'flag' },
    { l: 1, y: '2026', t: 'Primeira observação do Rio do Peixe', d: 'Erosão na Ponte Velha virou projeto em 3 semanas.', ic: 'visibility' },
    { l: 1, y: '2026', t: 'Guia: espécies para mata ciliar', d: 'Conhecimento produzido pelo projeto Mata ciliar.', ic: 'menu_book' },
    { l: 2, y: '2025', t: 'Enchente de março', d: 'Relatos, fotos e o que a comunidade fez — 64 registros.', ic: 'flood' },
    { l: 2, y: '1998', t: 'Histórias do moinho do Salto', d: 'Áudios de moradores antigos, transcritos pela escola.', ic: 'mic' },
  ];

  const votes = [
    { l: 1, t: 'Onde instalar o novo ponto de coleta?', st: 'Aberta', ends: '4 dias', pct: 38 },
    { l: 1, t: 'Prioridade do fundo comunitário 2027', st: 'Proposta', ends: 'Debate até 10/01', pct: 0 },
    { l: 2, t: 'Horário da feira de sábado', st: 'Encerrada', ends: '7h às 12h venceu', pct: 61 },
  ];

  const cats = [ // diretório completo — `s`: live | soon (espelha ServicesHubScreen)
    ['Comunicação', [['Chat', 'forum', 'live'], ['Eventos', 'event', 'live'], ['Alertas', 'warning', 'live'], ['Mapa', 'map', 'live']]],
    ['Economia', [['Mercado', 'storefront', 'live'], ['Compra coletiva', 'groups', 'live'], ['Hospedagem', 'cottage', 'live'], ['Demandas e ofertas', 'swap_horiz', 'live'], ['Trocas', 'handshake', 'live'], ['Entregas', 'local_shipping', 'live'], ['Carteira', 'account_balance_wallet', 'live']]],
    ['Serviços', [['Bem-estar', 'self_improvement', 'live'], ['Babás', 'child_care', 'soon'], ['Aluguéis', 'category', 'soon'], ['Hub digital', 'apps', 'soon']]],
    ['Governança', [['Votações', 'how_to_vote', 'live'], ['Moderação', 'gavel', 'live'], ['Assinaturas', 'card_membership', 'live']]],
    ['Vida no território', [['Recursos do território', 'water_drop', 'live'], ['Métricas', 'monitoring', 'live'], ['Saúde do território', 'eco', 'soon'], ['Sementes', 'potted_plant', 'soon'], ['Aprendizado', 'school', 'soon'], ['Assistente', 'auto_awesome', 'soon']]],
  ];

  return { P, SC, posts, projects, insights, resources, economy, memory, votes, cats };
})();
