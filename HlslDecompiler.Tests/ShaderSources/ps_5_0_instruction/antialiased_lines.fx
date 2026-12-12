float lineWidth;
float4 color;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	r0.xyz = ddx_coarse(float3(i.texcoord, i.texcoord1));
	r1 = ddy_coarse(float3(i.texcoord, i.texcoord1));
	r0.xyz = abs(r0.xyz) + abs(r1.xyz);
	r0.w = r0.z + r0.z;
	r0.w = 1 / r0.w;
	r0.z = r0.z + i.texcoord1;
	r0.z = saturate(r0.w * r0.z);
	r0.w = r0.z * -2 + 3;
	r0.z = r0.z * r0.z;
	r0.z = r0.z * r0.w;
	o.w = r0.z * color.w;
	r0.zw = i.texcoord.xy + float2(-0.5, -0.5);
	r0.zw = frac(r0.zw);
	r0.zw = r0.zw + float2(-0.5, -0.5);
	r0.xy = abs(r0.zw) / r0.xy;
	r0.x = min(r0.y, r0.x);
	r0.x = saturate(r0.x + -(lineWidth));
	r0.x = -(r0.x) + 1;
	o.xyz = r0.xxx * color.xyz;

	return o;
}
