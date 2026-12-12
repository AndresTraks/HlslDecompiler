float cells;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float2 r1;
	float3 r2;
	r0.xy = -0.5 + i.texcoord.xy;
	r0.xy = r0.xy * cells.xx;
	r0.zw = frac(r0.xy);
	r1 = r0.xy + -r0.zw;
	r2 = (r0.xyx >= 0) ? 0 : float3(1, 1, -1);
	r0.zw = (-r0.zw >= 0) ? 0 : r2.xy;
	r0.zw = r0.zw + r1.xy;
	r0.z = r0.w + r0.z;
	r0.z = r0.z * 0.5;
	r0.z = frac(r0.z);
	r0.z = r0.z + r0.z;
	o.xyz = r0.zzz * i.color.xyz;
	r0.yz = r0.xy * 0.5;
	r1 = frac(r0.yz);
	r0.yz = r0.yz + -r1.xy;
	r1 = (-r1.xy >= 0) ? 0 : r2.xy;
	r0.yz = r0.yz + r1.xy;
	r0.y = r0.x * 0.5 + -r0.y;
	r0.y = r0.z * r0.y;
	r0.x = (-r0.x >= 0) ? 0 : 1;
	r0.x = r2.z + r0.x;
	o.w = r0.x * r0.y;

	return o;
}
