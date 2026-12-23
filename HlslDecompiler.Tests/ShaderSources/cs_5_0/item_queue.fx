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
	if (cut < t0.p.y) {
		Item t1;
		t1.p = t0.p;
		t1.id = t0.id + 1000;
		outItems.Append(t1);
	}
}
