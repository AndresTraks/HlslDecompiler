struct M
{
	float4 a;
	float4 b;
	uint flags;
};

cbuffer C : register(b0)
{
	M m;
};

float4 main() : SV_Target
{
	float4 o;

	int r0;
	r0 = m.flags & 1;
	o = (r0.x != 0) ? m.a : m.b;

	return o;
}
