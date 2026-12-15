sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	r0 = half4(tex2D(s0, texcoord.xy));
	r0.x = -r0.x + 0.5;
	o.yzw = half3(r0.yzw);
	o.x = (r0.x >= 0) ? 1 : 0;

	return o;
}
