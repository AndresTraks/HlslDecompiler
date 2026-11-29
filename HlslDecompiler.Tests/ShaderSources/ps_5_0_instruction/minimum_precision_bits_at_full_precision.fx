min16float l : register(c0);
uint k : register(c1);

struct PS_IN
{
	min16float a : A;
	min16float2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int3 r0;
	r0.x = asint((float)(l));
	o.y = asfloat((1056964608 & ~8388607) | (r0.x & 8388607));
	r0 = asint((float3)(float3(i.a, i.b)));
	r0.yz = r0.yz ^ k;
	o.x = (float)r0.x;
	o.zw = (float2)(uint2)r0.yz;

	return o;
}
