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
	float t0 = s[k].b.x;
	return c.a * c.b.y + t0;
}
