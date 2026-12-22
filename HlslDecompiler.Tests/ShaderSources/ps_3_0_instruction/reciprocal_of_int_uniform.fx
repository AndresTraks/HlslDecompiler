int count;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float r0;
	r0 = 1.0 / count.x;
	o.xy = r0.xx * texcoord.xy;
	o.z = r0.x;
	o.w = 1;

	return o;
}
