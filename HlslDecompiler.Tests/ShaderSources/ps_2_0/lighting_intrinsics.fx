float3 lightDir;
float3 eyeDir;
float shininess;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = normalize(i.texcoord);
	float3 t1 = cross(t0, i.texcoord1);
	float t2 = sign(dot(eyeDir, t0));
	float t3 = dot(lightDir, t0);
	float t4 = -t3 >= 0 ? 0 : 1;
	float3 t5 = normalize(lightDir + eyeDir);
	float t6 = dot(t0, t5);
	float t7 = (-t6 >= 0 ? 0 : t4) * pow(t6, shininess);
	float t8 = t7 * t7;
	return t8 * t2 + float4(1, dot(t1, t1) / length(t1) * (t3 * t4), t7, 1);
}
