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
	float4 o;

	o.x = v.x * s.a;
	o.yz = v.yz * float2(s.d.c, s.e.y);
	o.w = v.w * s.f.z;

	return o;
}
