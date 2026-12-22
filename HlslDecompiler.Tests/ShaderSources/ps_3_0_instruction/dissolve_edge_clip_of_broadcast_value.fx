float4 params : register(c0);
float4 edgeColor : register(c1);
sampler2D tex : register(s0);
sampler2D noise : register(s1);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0.xy = params.zw * texcoord.xy;
	r0 = tex2D(noise, r0.xy);
	r0 = r0.x + -params.x;
	clip(r0);
	r0.x = r0.w + -params.y;
	r0.y = 1 / params.y;
	r0.y = r0.y * r0.w;
	r1 = tex2D(tex, texcoord.xy);
	r2 = lerp(edgeColor.xyz, r1.xyz, r0.yyy);
	o.xyz = (r0.xxx >= 0) ? r1.xyz : r2.xyz;
	o.w = r1.w;

	return o;
}
