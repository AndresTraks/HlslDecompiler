float4 key;
float thresh;
sampler2D t;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = tex2D(t, texcoord.xy);
	r1 = r0.w + -thresh.x;
	clip(r1);
	r1.xyz = r0.xyz + -key.xyz;
	r1.x = dot(r1.xyz, r1.xyz);
	r1.x = rsqrt(r1.x);
	r1.x = 1 / r1.x;
	r0.w = saturate(r1.x * 4);
	o = r0;

	return o;
}
