float4 offset;
float4 velocity;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(s, texcoord);
	float3 t1 = -texcoord.x >= 0 ? t0.zyx : tex2D(s, texcoord.yx).zyx;
	float t2 = -texcoord.x >= 0 ? t0.w : 1;
	float t3 = t2;
	[branch]
	if (t3 >= 0) {
		t2 = t1.y + velocity.x >= 0 ? t1.y + velocity.x : velocity.x + 1 + t1.y;
		t1.xy = t1.zx + velocity.yz >= 0 ? t1.zx + velocity.yz : velocity.yz + 1 + t1.zx;
		t1.z = t1.x - offset.y >= 0 ? t1.x - offset.y : t1.x + 1 - offset.y;
	} else {
		if (t3 < 0) {
			t1 = 0;
			t2 = 0;
		}
	}
	return float4(t2, t1);
}
