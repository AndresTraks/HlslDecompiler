int lightCount : register(i0);
float3 lightPositions[4];
float3 lightColors[4];
float3 cameraPosition;
float specularPower;
float2 uvScale;
sampler2D diffuseMap : register(s0);
sampler2D normalMap : register(s1);
samplerCUBE envMap : register(s2);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
	float2 texcoord3 : TEXCOORD3;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = 2 * tex2D(normalMap, i.texcoord3 * uvScale).xyz - 1;
	float3 t1 = normalize(i.texcoord1);
	float t2 = dot(i.texcoord2, t1);
	float3 t3 = t1 * -t2 + i.texcoord2;
	float3 t4 = normalize(t3);
	float3 t5 = 0.100000001;
	float t6 = 0;
	float4 t7 = tex2D(diffuseMap, i.texcoord3 * uvScale) * i.color;
	float3 t8 = normalize(t0.x * t4 + t0.y * cross(t1, t4) + t0.z * t1);
	float3 t9 = normalize(cameraPosition - i.texcoord);
	[loop]
	for (int i_ = 0; i_ < lightCount; i_++) {
		float3 t10 = lightPositions[t6] - i.texcoord;
		float3 t11 = normalize(t10);
		float t12 = pow(saturate(dot(t8, normalize(t11 + t9))), specularPower) + saturate(dot(t8, t11));
		float t13 = dot(t10, t10) + 1;
		t5 += t12 * lightColors[t6] / t13;
		t6++;
	}
	float t14 = 1 - saturate(dot(t8, t9));
	float t15 = t14 * t14;
	float t16 = t15 * t15;
	float3 t17 = texCUBE(envMap, reflect(-t9, t8)).xyz;
	return float4(t5 * t7.xyz + t16 * t17, t7.w);
}
