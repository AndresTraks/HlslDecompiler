float4x4 wvp;
float4 lights[4];
float4 colors[4];
int count;
bool useFog;
float4 fog;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 color : COLOR;
	float fog : FOG;
	float4 position : POSITION;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	o.position.x = dot(i.position, transpose(wvp)[0]);
	o.position.y = dot(i.position, transpose(wvp)[1]);
	o.position.w = dot(i.position, transpose(wvp)[3]);
	r0.x = dot(i.normal.xyz, lights[2].xyz);
	r0.x = max(r0.x, 0);
	r0.x = min(r0.x, 1);
	r0 = r0.x * colors[2];
	r1.x = dot(i.normal.xyz, lights[0].xyz);
	r1.x = max(r1.x, 0);
	r1.x = min(r1.x, 1);
	r1 = r1.x * colors[0];
	r2.x = dot(i.normal.xyz, lights[1].xyz);
	r2.x = max(r2.x, 0);
	r2.x = min(r2.x, 1);
	r2 = r2.x * colors[1];
	r3.xy = float2(0, 1);
	r3.x = (r3.x < count.x) ? 1 : 0;
	r3.z = (r3.x < count.x) ? 1 : 0;
	r2 = r2 * r3.z;
	r1 = r3.x * r1 + r2;
	r2.x = lerp(r3.x, 2, r3.z);
	r2.y = (r2.x < count.x) ? 1 : 0;
	r2.y = r2.y * r3.z;
	r0 = r2.y * r0 + r1;
	r1.x = dot(i.normal.xyz, lights[3].xyz);
	r1.x = max(r1.x, 0);
	r1.x = min(r1.x, 1);
	r1 = r1.x * colors[3];
	r3.x = lerp(r2.x, 3, r2.y);
	r2.x = (r3.x < count.x) ? 1 : 0;
	r2.x = r2.x * r2.y;
	o.color = r2.x * r1 + r0;
	r0.x = dot(i.position, transpose(wvp)[2]);
	r0.y = -r0.x + fog.y;
	o.position.z = r0.x;
	r0.x = r0.y * fog.x;
	r0.x = max(r0.x, 0);
	r0.x = min(r0.x, 1);
	r0.x = r0.x + -1;
	o.fog = useFog.x * r0.x + r3.y;

	return o;
}
