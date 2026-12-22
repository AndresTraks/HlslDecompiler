float texel;
sampler2D shadowMap;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float t0 = tex2Dproj(shadowMap, i.texcoord + float4(-texel, -texel, 0, 0)).x;
	float t1 = tex2Dproj(shadowMap, i.texcoord + float4(-texel, texel, 0, 0)).x;
	float t2 = tex2Dproj(shadowMap, i.texcoord + float4(texel, -texel, 0, 0)).x;
	float t3 = tex2Dproj(shadowMap, i.texcoord + float4(texel, texel, 0, 0)).x;
	float t4 = 0.25 * (t0 + t2 + t1 + t3);
	return t4 * i.color;
}
