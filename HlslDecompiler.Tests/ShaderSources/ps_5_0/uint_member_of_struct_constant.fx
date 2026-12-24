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
	return m.flags & 1 ? m.a : m.b;
}
