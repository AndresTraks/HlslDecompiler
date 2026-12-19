float4 lightColor : register(c0);
float3x3 basis;
float2 scales[2];
float4 tint;
float4 fade;
float4 rim : register(c8);
sampler2D albedo;
sampler2D mask : register(s3);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float t0 = dot(transpose(basis)[2], i.texcoord1);
	float t1 = saturate(dot(lightColor.xyz, float3(mul(i.texcoord1, (float3x2)basis), t0))) * lightColor.w;
	float2 t2 = i.texcoord * scales[0] + scales[1];
	float4 t3 = tex2D(albedo, t2) * tint;
	return t0 * rim + lerp(float4(t1 * t3.xyz, t3.w), fade, tex2D(mask, i.texcoord).x);
}
