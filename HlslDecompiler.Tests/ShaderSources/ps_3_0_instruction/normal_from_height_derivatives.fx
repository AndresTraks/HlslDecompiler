float scale;
sampler2D tex;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.z = 1;
	r1 = tex2D(tex, texcoord.xy);
	r0.w = ddx(r1.x);
	r1.x = ddy(r1.x);
	r0.y = -r1.x * scale.x;
	r0.x = -r0.w * scale.x;
	r0.z = dot(r0.xyz, r0.xyz);
	r1.z = rsqrt(r0.z);
	r1.xy = r0.xy * r1.zz;
	o.xyz = r1.xyz * 0.5 + 0.5;
	o.w = 1;

	return o;
}
