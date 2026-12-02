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
	float4 o;

	int4 r0;
	double2 d0;
	int r1;
	r0.x = items.IncrementCounter();
	items[r0.x].pos = float2(i.a, i.b);
	d0 = asdouble(uint2(asuint(i.lo.x), asuint(i.hi.x)), uint2(asuint(i.lo.y), asuint(i.hi.y)));
	d0.x = d0.y + d0.x;
	r0.x = asint((float)d0.x);
	r1 = i.k;
	r0.y = asint((float)transpose(weights[r1.x / 1])[0].x);
	r0.zw = int2(0, 1065353216);
	o = asfloat(r0);

	return o;
}
