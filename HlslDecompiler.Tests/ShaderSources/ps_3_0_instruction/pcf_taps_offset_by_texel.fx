float texel;
sampler2D shadowMap;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xyz = float3(-1, 0, 1);
	r1 = texel.x * r0.xxyy + i.texcoord;
	r1 = tex2Dproj(shadowMap, r1);
	r2 = texel.x * r0.zxyy + i.texcoord;
	r2 = tex2Dproj(shadowMap, r2);
	r0.w = r1.x + r2.x;
	r1 = texel.x * r0.xzyy + i.texcoord;
	r1 = tex2Dproj(shadowMap, r1);
	r0.x = r0.w + r1.x;
	r1 = texel.x * r0.zzyy + i.texcoord;
	r1 = tex2Dproj(shadowMap, r1);
	r0.x = r0.x + r1.x;
	r0.x = r0.x * 0.25;
	o = r0.x * i.color;

	return o;
}
