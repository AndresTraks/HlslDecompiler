float cut;

struct Item
{
	float3 p;
	uint id;
};

ConsumeStructuredBuffer<Item> inItems : register(u0);
AppendStructuredBuffer<Item> outItems : register(u1);

[numthreads(64, 1, 1)]
void main()
{
	Item t0 = inItems.Consume();
	int t1 = asint(t0.id);
	if (cut < t0.p.y) {
		Item t2;
		t2.p = t0.p;
		t2.id = t1 + 1000;
		outItems.Append(t2);
	}
}
