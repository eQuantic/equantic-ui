# Is an object a page hands a component that loads still the page's own, once the page has hydrated? A probe over the runtime's own spec.
p='src/eQuantic.UI.Runtime/src/shared/lowering/'
t=open(p+'server-data.spec.ts',encoding='utf-8').read()
i=t.rindex('});')
t=t[:i]+'''
  it('PROBE: leaves an argument the object its page handed', async () => {
    win.__INITIAL_STATE__ = { 'r0/App.Watch@1.0': { symbols: ['acme'], title: 'Loaded' } };
    const symbols = ['acme'];
    let watch: Watch | undefined;
    await shown(symbols, (list) => [(watch = new Watch(list))]);
    expect(watch!.title).toBe('Loaded');
    expect(watch!.symbols).toEqual(symbols);
    expect(watch!.symbols === symbols).toBe(true);
  });

  it('PROBE: gives each instance a list of its own', async () => {
    class Basket extends StatelessComponent {
      static $typeId = 'App.Basket';
      static $hydration = { lines: 'declared' } as const;
      lines: string[] = [];
      build(): VisualNodeValue {
        return node(new Text(this.lines.join('+')));
      }
    }
    win.__INITIAL_STATE__ = { 'r0/App.Basket@1.0': { lines: ['tea'] } };
    const made: Basket[] = [];
    const seen = await shown(0, () => [(made.push(new Basket()), made[made.length - 1])], (n) => (made[0].lines.push('milk'), n + 1));
    expect(seen).toEqual(['tea', 'tea']);
  });
});
'''
open(p+'argument.spec.ts','w',encoding='utf-8').write(t)
