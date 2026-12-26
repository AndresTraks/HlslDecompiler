bool skin : register(b0);
float4 bones[60];
float4x4 wvp;

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
	float4 blendindices : BLENDINDICES;
	float4 color : COLOR;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 t0;
	if (skin) {
		float t1 = i.blendweight.x == 0 ? 1.0 : 0;
		float t2;
		if (i.blendweight.x == 0) {
			float t3 = trunc(3 * i.blendindices.x);
			t0.xyz = i.blendweight.x * float3(dot(i.position, bones[t3]), dot(i.position, bones[t3 + 1]), dot(i.position, bones[t3 + 2]));
			t2 = 1;
		} else {
			float t4;
			if (i.blendweight.x == 0) {
				t0.xyz = 0;
				t4 = 1;
			} else {
				t4 = i.blendweight.y == 0 ? 1.0 : 0;
				if (i.blendweight.y == 0) {
					t0.xyz = 0;
				} else {
					float t5 = trunc(3 * i.blendindices.y);
					t0.xyz = i.blendweight.y * float3(dot(i.position, bones[t5]), dot(i.position, bones[t5 + 1]), dot(i.position, bones[t5 + 2]));
				}
			}
			t2 = t1 + t4 > 0 ? 1 : 0;
		}
		float t6;
		if (t2 != 0) {
			t6 = 1;
		} else {
			t6 = i.blendweight.z == 0 ? 1.0 : 0;
			if (i.blendweight.z != 0) {
				float t7 = trunc(3 * i.blendindices.z);
				t0.xyz += i.blendweight.z * float3(dot(i.position, bones[t7]), dot(i.position, bones[t7 + 1]), dot(i.position, bones[t7 + 2]));
			}
		}
		if (t6 == 0) {
			if (i.blendweight.w != 0) {
				float t8 = trunc(3 * i.blendindices.w);
				t0.xyz += i.blendweight.w * float3(dot(i.position, bones[t8]), dot(i.position, bones[t8 + 1]), dot(i.position, bones[t8 + 2]));
			}
		}
		t0.w = 1;
	} else {
		t0 = i.position;
	}
	o.position = mul(t0, wvp);
	o.color = i.color;

	return o;
}
