float x;

float4 main(float4 a : A) : SV_Target
{
	float4 o;

	int r0;
	r0 = asint(x + 3);
	r0 = (uint)asfloat(r0.x);
	o.xyw = (float3)(uint3)r0.xxx;
	o.z = a.x;

	return o;
}
