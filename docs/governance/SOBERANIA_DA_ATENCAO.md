# Soberania da atenção — fundamentação pública

Este documento preserva a investigação e os princípios anteriormente apresentados na página institucional. A versão voltada ao público geral é [Sua atenção](https://sraphaz.github.io/arah/soberania-da-atencao.html).

São referências e diretrizes de produto, não uma auditoria de todas as versões do Arah ou das plataformas citadas.

## O que acontece quando você olha uma tela?

Em parte da indústria digital, o que você vê não depende só do que escolheu seguir. Sistemas observam sinais de uso, estimam o que pode interessar ou provocar uma reação e ajustam a experiência para atender a determinados objetivos.

1.  **Observar** — O que você abriu, tocou, viu ou buscou.
2.  **Interpretar** — Sinais podem estimar interesses e hábitos.
3.  **Prever** — Qual a chance de você clicar, comprar ou voltar?
4.  **Intervir** — O sistema muda o que aparece e quando.
5.  **Aprender** — Sua reação alimenta novas decisões.

↶ A resposta volta ao sistema e o ciclo se repete.

Em 2024, a [FTC](https://www.ftc.gov/reports/look-behind-screens-examining-data-practices-social-media-video-streaming-services), autoridade de proteção do consumidor dos Estados Unidos, publicou uma investigação com nove grandes empresas de redes sociais e vídeo. O relatório documentou coleta extensiva, rastreamento e uso de informações pessoais em sistemas automatizados, com riscos à privacidade. Nem todo dado coletado ou algoritmo tem esse fim.

## Uma arquitetura invisível, em quatro camadas.

Quinze práticas que ajudam a entender o ecossistema. São possibilidades e técnicas conhecidas da indústria, não uma lista de tudo o que cada aplicativo faz.

### Observação

Telemetria comportamental  
Toques, páginas abertas, rolagem, duração de sessões e reprodução de vídeos.

Microcomportamentos  
Pausas, repetições, abandono e eventos de captura de tela quando a plataforma permite detectá-los.

Informações do dispositivo  
Modelo, sistema operacional, idioma, rede, nível da bateria e identificadores.

Contexto e rotina  
Horários, frequência de uso e localização, aproximada ou precisa conforme o acesso disponível.

Rastreamento entre serviços  
Cookies, pixels, identificadores publicitários e componentes de terceiros podem associar atividades.

### Representação e previsão

Resolução de identidade  
Relacionar contas, sessões ou dispositivos a uma mesma pessoa.

Grafos sociais  
Mapear contatos, relações, proximidade e padrões de interação.

Perfilamento comportamental  
Construir segmentos de audiência e deduzir preferências ou interesses não declarados.

Inferência preditiva  
Estimar probabilidades de retorno, compra, interação ou abandono. Previsões podem estar erradas.

### Intervenção na experiência

Recomendação algorítmica  
Escolher quais conteúdos, produtos ou perfis apresentar.

Classificação e distribuição  
Definir a ordem, frequência e alcance de publicações.

Personalização persuasiva  
Ajustar mensagens, ofertas e notificações conforme previsões de reação.

Arquitetura de retenção  
Remover pontos de parada, criar estímulos de retorno ou incentivar uso contínuo.

### Otimização comercial

Atribuição e monetização  
Relacionar anúncios, cliques e outros contatos a conversões e receitas.

Experimentação comportamental  
Comparar versões de uma interface ou experiência para avaliar quais atingem a meta escolhida.

A tecnologia não é o problema por si só. É preciso perguntar: qual é a finalidade, quem se beneficia, que dados são necessários e quem pode escolher?

## Isso já é documentado.

As políticas e publicações das próprias empresas ajudam a tornar essa infraestrutura visível.

### Instagram

A Meta explica como sistemas preditivos organizam Feed, Stories e Reels, usando sinais para estimar a relevância de conteúdos e decidir o que mostrar.

[Explicação da Meta](https://about.fb.com/br/news/2023/06/como-a-inteligencia-artificial-influencia-o-que-voce-ve-no-facebook-e-no-instagram/)

### WhatsApp

A política descreve informações sobre uso, duração e frequência de atividades, aparelho, bateria, conexão e localização. Metadados não equivalem ao conteúdo das conversas pessoais criptografadas.

[Política de privacidade](https://www.whatsapp.com/legal/privacy-policy)

### Mercado Livre

A declaração inclui navegação, buscas, compras e informações dos dispositivos, inclusive sobre alguns aplicativos instalados. Há controles de personalização de publicidade.

[Dados coletados](https://www.mercadolivre.com.br/privacidade/declaracao-privacidade/30988) · [Preferências](https://www.mercadolivre.com.br/privacidade/declaracao-privacidade/1.6/como-configurar-preferencias-publicidade_40984)

**E o print da tela?** O [Android 14](https://developer.android.com/about/versions/14/features/screenshot-detection) e o [iOS](https://developer.apple.com/documentation/UIKit/UIApplication/userDidTakeScreenshotNotification) oferecem formas de detectar certos eventos de captura de tela. Isso não prova que os aplicativos citados coletem esse evento para fins comerciais, nem significa que a câmera saiba para onde você olha. É importante distinguir capacidade técnica, prática documentada e hipótese.

## Quando o design disputa a nossa atenção.

A interface também pode orientar nossas escolhas. Algumas estratégias tornam mais difícil interromper, recusar ou decidir com calma.

- **Uso sem fim** — Rolagem infinita e reprodução automática removem pontos naturais de parada.
- **Reativação constante** — Notificações de recomendação e lembretes de retorno podem interromper a vida fora da tela.
- **Validação social** — Contadores e classificações podem deslocar a importância do vínculo para a busca de reconhecimento.
- **Urgência e escassez** — Alertas de perda, prazos artificiais e pressão comercial podem precipitar decisões.
- **Escolhas desiguais** — É fácil aceitar, compartilhar dados ou assinar, mas pode ser difícil recusar, apagar ou cancelar.
- **Amplificação emocional** — O engajamento pode favorecer reações intensas, ainda que elas não expressem satisfação ou bem-estar.

Quando o design engana ou dificulta escolhas legítimas, entra no campo dos *dark patterns* (padrões manipulativos). Veja o [relatório da FTC sobre o tema](https://www.ftc.gov/reports/bringing-dark-patterns-light). Nem toda notificação, recomendação ou rolagem é manipulativa.

Uma escolha de finalidade

## Conectar pessoas ao território, não à tela.

O Arah existe para aproximar vizinhos, produtores, projetos, eventos e decisões de quem vive no mesmo lugar. Não precisa da venda da atenção para justificar sua existência.

| Dimensão     | Modelo orientado à extração de atenção    | Princípios do Arah                                                      |
|--------------|-------------------------------------------|-------------------------------------------------------------------------|
| Atenção      | Maximize o tempo de tela.                 | Ajude a pessoa a resolver o que precisa e voltar à vida.                |
| Dados        | Use o comportamento como ativo comercial. | Trate informações como responsabilidade e colete o necessário.          |
| Feed         | Otimize a probabilidade de reação.        | Priorize relevância territorial e critérios compreensíveis.             |
| Notificações | Provoque retorno e consumo.               | Comunique acontecimentos e respostas úteis.                             |
| Receita      | Comercialize impressões e segmentação.    | Sem anúncios e sem venda de dados; serviços e transações transparentes. |
| Sucesso      | Mais sessões, impressões, permanência.    | Mais necessidades resolvidas e cooperação no mundo real.                |

### Uma sessão curta pode ser uma missão cumprida.

Imagine abrir o Arah, descobrir que um mutirão precisa de mudas, encontrar quem pode ajudar e fechar o app. O resultado está na margem do rio que será replantada, não nos minutos que você permaneceu no feed.

[Conheça a missão e o modelo de sustentabilidade do Arah.](https://sraphaz.github.io/arah/sobre.html)

Princípios de desenvolvimento

## O que faz sentido observar — e o que não faz.

Uma plataforma precisa de alguns dados para funcionar, oferecer segurança e prestar serviços. O compromisso é limitar sua utilização à finalidade legítima.

### Dados funcionais

Para realizar o que a pessoa pediu.

- Perfil e territórios escolhidos.
- Postagens, comentários e curtidas.
- Pedidos, ofertas e preferências explícitas.
- Informações necessárias a transações.

### Uso restrito

Quando necessário e proporcional.

- Diagnóstico de falhas e segurança.
- Indicadores agregados de utilização.
- Localização para uma função escolhida, como uma entrega.
- Melhorias de acessibilidade e usabilidade.

### Rejeitar a exploração

Não orientar o produto por essas práticas.

- Monitoramento oculto para captura de atenção.
- Perfilamento psicológico para persuasão.
- Rastreamento publicitário entre apps.
- Venda de perfis comportamentais.

## Transparência precisa ser verificável.

Não basta uma promessa de marketing. O compromisso com a soberania da atenção deve orientar decisões de produto, arquitetura e governança.

**Minimização e finalidade**

Documentar o que é necessário, limitar retenção e evitar usos incompatíveis com a finalidade original.

**Autonomia de escolha**

Buscar critérios compreensíveis de ordenação e preferências explícitas, sem criar dependência de perfis ocultos.

**Controle de terceiros**

Revisar bibliotecas, integrações e destinos de dados para identificar e evitar rastreamento não autorizado.

**Direitos e governança**

Facilitar o acesso às informações pessoais e o exercício dos direitos previstos em lei, inclusive exportação e exclusão quando aplicáveis.

**Indicadores de utilidade**

Pesquisar resultados concretos para as comunidades, sem tratar a permanência digital como fim em si mesma.

**Código e fiscalização**

Manter o código disponível e incentivar revisão, testes e participação das comunidades.

**Compromissos e estado do produto:** esta página comunica a orientação do Arah, não uma certificação de que todos os controles já foram implementados ou auditados em todas as versões e instalações. O acompanhamento pode ser feito pelo [código público](https://github.com/sraphaz/arah). O tratamento de dados deve observar a [LGPD](https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709compilado.htm), incluindo finalidade, necessidade, transparência e os direitos aplicáveis a decisões automatizadas.

## Fontes para investigar por conta própria.

Documentos públicos e referências técnicas que fundamentam esta página.

- [FTC — A Look Behind the Screens (2024)](https://www.ftc.gov/reports/look-behind-screens-examining-data-practices-social-media-video-streaming-services)

  Investigação sobre coleta, rastreamento e sistemas automatizados em plataformas digitais.

- [FTC — Bringing Dark Patterns to Light (2022)](https://www.ftc.gov/reports/bringing-dark-patterns-light)

  Práticas de interface que podem prejudicar escolhas livres.

- [Meta — Como a IA influencia o que você vê (2023)](https://about.fb.com/br/news/2023/06/como-a-inteligencia-artificial-influencia-o-que-voce-ve-no-facebook-e-no-instagram/)

- [WhatsApp — Política de privacidade](https://www.whatsapp.com/legal/privacy-policy)

- [Mercado Livre — Declaração de privacidade](https://www.mercadolivre.com.br/privacidade/declaracao-privacidade)

- [Google Analytics — Caminhos de atribuição](https://support.google.com/analytics/answer/10595568)

- [Android — Detecção de capturas de tela](https://developer.android.com/about/versions/14/features/screenshot-detection) e [Apple — Notificação de captura de tela](https://developer.apple.com/documentation/UIKit/UIApplication/userDidTakeScreenshotNotification)

- [Brasil — Lei Geral de Proteção de Dados Pessoais (Lei nº 13.709/2018)](https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709compilado.htm)

## A tecnologia a serviço da existência.

O Arah quer que a informação encontre seu propósito na vida real: no encontro entre vizinhos, no comércio local, no cuidado com a natureza e nas decisões sobre o lugar que habitamos.

<a href="https://arah-piloto.web.app" class="btn bl">Encontrar meu território</a>
