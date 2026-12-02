int1x1 weights[8];

struct Item
{
	float2 pos;
	float scale;
};

RWStructuredBuffer<Item> items : register(u1);

struct PS_IN
{
	float a : A;
	float b : B;
	nointerpolation uint2 lo : LO;
	nointerpolation uint2 hi : HI;
	nointerpolation uint k : K;
};

float4 main(PS_IN i) : SV_Target
{
	items[items.IncrementCounter()].pos = float2(i.a, i.b);
	return float4((float)(asdouble(i.hi.x, i.hi.y) + asdouble(i.lo.x, i.lo.y)), (float)(weights[i.k]), 0, 1);
}
