struct A
{
	float4 a;
};

struct B : A
{
	float2 b;
};

B c;

StructuredBuffer<B> s : register(t0);

float4 main(nointerpolation uint k : K) : SV_Target
{
	float4 o;

	float r0;
	r0 = s[k].b.x;
	o = c.a * c.b.y + r0.x;

	return o;
}
