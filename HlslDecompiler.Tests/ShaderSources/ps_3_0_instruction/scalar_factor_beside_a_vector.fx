float4 p;
sampler2D t;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float r2;
	r0 = tex2D(t, texcoord.xy);
	r1.xyz = -r0.xyz + 1;
	r1.xyz = p.www * r1.xyz + r0.xyz;
	r1.w = dot(r0.xyz, float3(0.299, 0.587, 0.114));
	r2 = -r1.w + p.z;
	r1.w = r1.w + -p.x;
	r1.xyz = (r2.xxx >= 0) ? r0.xyz : r1.xyz;
	r0.xyz = r0.xyz * p.yyy;
	o.w = r0.w;
	o.xyz = (r1.www >= 0) ? r1.xyz : r0.xyz;

	return o;
}
