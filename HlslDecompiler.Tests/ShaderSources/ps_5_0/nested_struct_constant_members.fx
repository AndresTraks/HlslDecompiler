struct N
{
	float c;
};

struct S
{
	float a;
	N d;
	float2 e;
	float3 f;
};

S s;

float4 main(float4 v : V) : SV_Target
{
	return v * float4(s.a, s.d.c, s.e.y, s.f.z);
}
