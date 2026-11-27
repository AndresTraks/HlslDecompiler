min16float strength;
uint mask;
uint shift;
uint2 pair;

float4 main() : SV_Target
{
	float4 o;

	int r0;
	r0 = (uint)mask >> shift;
	o.y = (float)(uint)r0.x;
	o.zw = (float2)(uint2)pair.xy;
	o.x = strength;

	return o;
}
