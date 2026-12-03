using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public sealed class WeightGame : MonoBehaviour
    {
        enum Phase { Intro, Incoming, Exploring, Verified, Packed, Shipped, Complete, Exited }

        [Header("Orders")]
        public WeightOrderData[] orders;
        public WeightCube parcelPrefab;
        public bool researchMode;
        [Min(0)] public int shuffleSeed;
        [Range(1, 5)] public int developerStartOrder = 1;
        public bool startAutomatically;
        [Min(0.1f)] public float orderTransition = 1.5f;

        [Header("Stations")]
        public WeightSlot[] incoming, sorting, packing;
        public ScaleController scale;
        public WeightSlot parcelHome, deliverySlot;
        public Collider[] supportSurfaces;
        public Transform stock, doorLeaf;
        public Vector3 doorOffset = new(-1.1f, 0, 0);
        public WeightDisplay display;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip introClip, arrivalClip, verifyClip, packClip, shipClip, completeClip;

        [Header("Optional visual correction — assign render-only child transforms")]
        public bool correctHandVisuals;
        public XRRig rig;
        public Transform leftVisual, rightVisual;
        [Min(1f)] public float visualReturnSpeed = 12f;

        readonly List<WeightCube> products = new();
        readonly HashSet<WeightCube> verified = new();
        WeightSlot[] destinations;
        Bounds[] supports;
        WeightSessionResult session;
        WeightOrderResult record;
        WeightCube parcel;
        ExperimentLogger logger;
        System.Random random;
        Phase phase;
        int orderIndex;
        float shiftStarted, orderStarted;
        string message;
        Vector3 doorClosed, leftAtRest, rightAtRest;
        bool leftAligned, rightAligned, ready;
        public bool Cleaning { get; private set; }

        WeightOrderData Order => orders[orderIndex];
        bool Active => phase is Phase.Exploring or Phase.Verified;
        bool NoHolds => products.All(x => !x.Held);
        bool Sorting => Order.rule == WeightRule.Sort;
        WeightCube[] Sorted => sorting.Select(x => x.Product && x.Product.Settled ? x.Product : null).ToArray();
        WeightCube[] AtPack => packing.Select(x => x.Product).Where(x => x && x.Settled).ToArray();
        bool TicketMatchesPack => verified.Count > 0 && verified.SetEquals(AtPack);

        void Start()
        {
            if (!ReferencesValid())
            {
                Debug.LogError("Weight: 필수 참조 또는 주문 데이터가 누락되었습니다.", this);
                enabled = false;
                return;
            }

            supports = supportSurfaces.Where(x => x).Select(x => x.bounds).ToArray();
            destinations = scale.slots.Concat(sorting).Concat(packing).Append(deliverySlot).ToArray();
            doorClosed = doorLeaf.localPosition;
            if (leftVisual) leftAtRest = leftVisual.localPosition;
            if (rightVisual) rightAtRest = rightVisual.localPosition;
            display.Bind(this);
            ready = true;
            ResetShift();
            if (startAutomatically) StartShift();
        }

        bool ReferencesValid() =>
            orders != null && orders.Length > 0 && incoming != null && sorting?.Length == 3 &&
            packing != null && scale && scale.slots != null && parcelPrefab && parcelHome && deliverySlot &&
            stock && doorLeaf && display && rig && supportSurfaces != null && display.Valid &&
            incoming.Concat(sorting).Concat(packing).Concat(scale.slots).All(x => x) &&
            orders.All(x => x && x.products != null && x.products.Length > 0 &&
                x.products.Length <= incoming.Length && x.products.All(p => p != null && p.prefab && !string.IsNullOrWhiteSpace(p.objectId)) &&
                x.products.Select(p => p.objectId).Distinct().Count() == x.products.Length &&
                (x.rule != WeightRule.Sort || x.products.Length == sorting.Length));

        [ContextMenu("Reset Shift (Play Mode)")]
        public void ResetShift()
        {
            if (!ready || phase == Phase.Exited) return;
            SaveInterruption();
            StopAllCoroutines();
            ClearStock();
            session = null;
            record = null;
            orderIndex = 0;
            phase = Phase.Intro;
            message = "오늘의 주문을 처리해 주십시오.";
            doorLeaf.localPosition = doorClosed;
            Play(introClip);
            Refresh();
        }

        [ContextMenu("Start at Developer Order (Play Mode)")]
        public void StartDeveloperOrder()
        {
            if (!ready || phase == Phase.Exited) return;
            ResetShift();
            StartAt(Mathf.Clamp(developerStartOrder - 1, 0, orders.Length - 1));
        }

        public void StartShift()
        {
            if (ready && phase == Phase.Intro) StartAt(0);
        }

        void StartAt(int index)
        {
            random = shuffleSeed == 0 ? new System.Random() : new System.Random(shuffleSeed);
            session = new WeightSessionResult
            {
                participantId = Guid.NewGuid().ToString("N"),
                museumVisitId = MuseumSession.VisitId,
                mode = researchMode ? "Research" : "Visitor",
                totalOrders = orders.Length
            };
            WeightResults.Publish(session);
            shiftStarted = Time.unscaledTime;
            try { logger ??= new ExperimentLogger("Weight", "distribution"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { Debug.LogWarning($"Weight CSV unavailable: {e.Message}", this); }
            BeginOrder(index);
        }

        void BeginOrder(int index)
        {
            ClearStock();
            orderIndex = index;
            phase = Phase.Incoming;
            orderStarted = Time.unscaledTime;
            var lineup = Order.products.ToArray();
            if (Order.shuffle || (researchMode && Sorting))
                for (int i = lineup.Length - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (lineup[i], lineup[j]) = (lineup[j], lineup[i]);
                }

            record = new WeightOrderResult
            {
                participantId = session.participantId,
                orderId = Order.orderId,
                initialPlacement = lineup.Select(item => item.objectId).ToArray(),
                decisionTime = -1f
            };
            for (int i = 0; i < lineup.Length; i++)
            {
                var item = lineup[i];
                var cube = Instantiate(item.prefab, stock);
                cube.transform.position = incoming[i].transform.position + new Vector3(-0.08f, cube.halfSize.y + 0.045f, 0.11f);
                cube.Initialize(this, item.objectId, item.units, item.movementRatio, incoming[i], true);
                products.Add(cube);
            }
            message = "상품 입고 중";
            Play(arrivalClip);
            Refresh();
        }

        internal bool CanGrab(WeightCube cube) => !Cleaning && (cube == parcel ? phase == Phase.Packed : Active);

        internal bool TryDock(WeightCube cube, bool released)
        {
            if (Cleaning || (cube != parcel && !Active) || (cube == parcel && phase != Phase.Packed)) return false;
            WeightSlot nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i <= destinations.Length; i++)
            {
                var slot = i == destinations.Length ? cube.Home : destinations[i];
                bool allowed = slot == cube.Home || (cube == parcel ? slot == deliverySlot :
                    slot.station == WeightStation.Pack ||
                    (Sorting ? slot.station == WeightStation.Sort : slot.station == WeightStation.Scale));
                if (!allowed || !slot.CanReceive(cube.transform.position, cube.Bottom)) continue;
                if (!released && Mathf.Abs(cube.Bottom - slot.transform.position.y) > 0.055f) continue;
                float distance = (slot.transform.position - cube.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = slot;
            }
            if (!nearest) return false;
            cube.Dock(nearest, true);
            return true;
        }

        internal void Recover(WeightCube cube)
        {
            if (cube.Home && !cube.Home.Product) cube.Dock(cube.Home, true);
        }

        internal void OnSettled(WeightCube cube)
        {
            if (phase == Phase.Incoming && products.All(x => x.Settled))
            {
                phase = Phase.Exploring;
                orderStarted = Time.unscaledTime;
                message = Sorting ? "세 상품을 들어 보고 분류 트레이에 놓으세요." :
                    "그립으로 상품을 들어 저울 위에 놓으세요.";
            }
            if (Active && cube.Slot.station == WeightStation.Scale && record.firstSelectedObject == null)
            {
                record.firstSelectedObject = cube.ObjectId;
                record.decisionTime = Time.unscaledTime - orderStarted;
                Log("first_selection");
            }
            if (phase == Phase.Verified &&
                (verified.Contains(cube) ? cube.Slot.station == WeightStation.Incoming :
                    cube.Slot.station is WeightStation.Pack or WeightStation.Scale or WeightStation.Sort))
            {
                verified.Clear();
                phase = Phase.Exploring;
                message = "상품 구성이 바뀌었습니다. 다시 검수해 주세요.";
            }
            Refresh();
        }

        public void VerifyScale()
        {
            if (!Active || Sorting || !NoHolds) return;
            var goods = scale.ReadSettled();
            if (goods.Length == 0) return;
            record.scaleCheckCount++;
            session.scaleChecks++;
            Verify(goods, Order.Accepts(goods.Length, ScaleController.Sum(goods)));
        }

        public void VerifySort()
        {
            if (!Active || !Sorting || !NoHolds) return;
            var goods = Sorted;
            if (goods.Any(x => !x)) return;
            record.sortingCheckCount++;
            if (record.firstSortOrder == null)
            {
                record.firstSortOrder = Ids(goods);
                record.decisionTime = Time.unscaledTime - orderStarted;
                Log("first_sort");
            }
            bool ordered = goods.Select(x => x.Units).SequenceEqual(goods.Select(x => x.Units).OrderBy(x => x));
            if (ordered) record.finalSortOrder = Ids(goods);
            Verify(goods, ordered);
        }

        void Verify(WeightCube[] goods, bool accepted)
        {
            verified.Clear();
            phase = accepted ? Phase.Verified : Phase.Exploring;
            if (accepted) verified.UnionWith(goods);
            message = accepted ? "상품 확인이 완료되었습니다. 포장을 진행해 주십시오." :
                "주문 조건과 일치하지 않습니다. 상품을 바꿔 다시 검수하세요.";
            Log(accepted ? "verification_passed" : "verification_failed");
            Play(verifyClip);
            Refresh();
        }

        public void Pack()
        {
            if (phase != Phase.Verified || !NoHolds || !TicketMatchesPack) return;
            phase = Phase.Packed;
            record.deliveredObjectIds = Ids(AtPack);
            foreach (var cube in products)
            {
                cube.ClearSlot();
                cube.gameObject.SetActive(false);
            }
            parcel = Instantiate(parcelPrefab, stock);
            parcel.transform.position = parcelHome.transform.position + Vector3.up * (parcel.halfSize.y + 0.14f);
            parcel.Initialize(this, "PARCEL_" + Order.orderId, verified.Sum(x => x.Units), 1f, parcelHome, true);
            parcel.SetManifest(Order.orderId, record.deliveredObjectIds);
            message = "포장된 상자를 배송구에 놓으세요.";
            Play(packClip);
            Refresh();
        }

        public void Ship()
        {
            if (!CanShip()) return;
            phase = Phase.Shipped;
            record.orderCompleted = true;
            record.orderSeconds = Time.unscaledTime - orderStarted;
            record.products = Snapshot();
            session.orders.Add(record);
            session.deliveries++;
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            Log("order_completed");
            parcel.ClearSlot();
            parcel.gameObject.SetActive(false);
            message = orderIndex == 0 ? "첫 번째 주문이 처리되었습니다." : "주문이 처리되었습니다.";
            Play(shipClip);
            Refresh();
            StartCoroutine(NextOrder());
        }

        bool CanShip() => phase == Phase.Packed && parcel && deliverySlot.Product == parcel && parcel.Settled &&
            parcel.PackedOrderId == Order.orderId && parcel.PackedProductIds != null &&
            parcel.PackedProductIds.SequenceEqual(record.deliveredObjectIds);

        IEnumerator NextOrder()
        {
            yield return new WaitForSecondsRealtime(orderTransition);
            if (orderIndex + 1 < orders.Length)
            {
                BeginOrder(orderIndex + 1);
                yield break;
            }

            phase = Phase.Complete;
            ClearStock();
            session.completed = session.deliveries == orders.Length;
            if (session.completed && MuseumSession.CurrentHall == "Weight") MuseumSession.CompleteCurrentHall();
            message = "오늘의 주문이 모두 처리되었습니다. 근무해 주셔서 감사합니다.";
            Write("shift_completed", JsonUtility.ToJson(session));
            Play(completeClip);
            Refresh();
        }

        public void Exit()
        {
            if (!ready || phase == Phase.Exited || !SceneTransition.CanLoad("CentralHall")) return;
            SaveInterruption();
            phase = Phase.Exited;
            StopAllCoroutines();
            ClearStock();
            Refresh();
            SceneTransition.Load("CentralHall");
        }

        internal float SupportHeight(Vector3 center, Vector3 extent)
        {
            float height = 0f;
            foreach (var bounds in supports)
                if (center.x + extent.x > bounds.min.x && center.x - extent.x < bounds.max.x &&
                    center.z + extent.z > bounds.min.z && center.z - extent.z < bounds.max.z)
                    height = Mathf.Max(height, bounds.max.y);
            return height;
        }

        internal void AlignVisual(Transform hand, Vector3 offset)
        {
            if (!correctHandVisuals || !hand) return;
            if (hand == rig.leftHand && leftVisual)
            {
                leftVisual.localPosition = leftAtRest + leftVisual.parent.InverseTransformVector(offset);
                leftAligned = true;
            }
            else if (hand == rig.rightHand && rightVisual)
            {
                rightVisual.localPosition = rightAtRest + rightVisual.parent.InverseTransformVector(offset);
                rightAligned = true;
            }
        }

        internal void RestoreVisual(Transform hand)
        {
            if (hand == rig.leftHand) leftAligned = false;
            if (hand == rig.rightHand) rightAligned = false;
        }

        void Update()
        {
            if (!ready) return;
            if (phase == Phase.Complete)
                doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, doorClosed + doorOffset, Time.unscaledDeltaTime);
            if (leftVisual && (!leftAligned || !correctHandVisuals))
                leftVisual.localPosition = Vector3.Lerp(leftVisual.localPosition, leftAtRest, visualReturnSpeed * Time.unscaledDeltaTime);
            if (rightVisual && (!rightAligned || !correctHandVisuals))
                rightVisual.localPosition = Vector3.Lerp(rightVisual.localPosition, rightAtRest, visualReturnSpeed * Time.unscaledDeltaTime);
        }

        internal void Refresh()
        {
            if (!ready) return;
            bool intro = phase == Phase.Intro;
            bool complete = phase == Phase.Complete;
            bool sort = !intro && Sorting;
            display.orderNumber.text = intro ? "SHIFT CHECK-IN" : Order.showEmptyGraphic ? $"FINAL ORDER / {orders.Length:000}" :
                $"ORDER {Order.orderId} / {orders.Length:000}";
            display.orderTitle.text = intro ? "무게 상점에 오신 것을 환영합니다." : Order.title;
            display.request.text = intro ? "본 상점은 물건을 판매하지 않습니다. 무게만을 판매합니다." : Order.request;
            display.goal.text = intro ? "" : Order.goal;
            display.status.text = phase switch
            {
                Phase.Intro or Phase.Complete => message,
                Phase.Shipped => "STATUS: COMPLETED\n" + message,
                _ => "STATUS: PROCESSING\n" + message
            };
            foreach (var slot in sorting) slot.transform.parent.gameObject.SetActive(sort && !complete);
            foreach (var label in display.trayNumbers) label.transform.parent.gameObject.SetActive(sort && !complete);
            display.emptyGraphic.SetActive(!intro && Order.showEmptyGraphic && !complete);
            display.receiptPanel.SetActive(complete);
            if (complete)
            {
                var time = TimeSpan.FromSeconds(session.workingSeconds);
                display.receipt.text = $"ORDERS PROCESSED   {session.deliveries:00}/{session.totalOrders:00}\n" +
                    $"DELIVERIES         {session.deliveries:00}\nWORKING TIME       {(int)time.TotalMinutes:00}:{time.Seconds:00}\n" +
                    $"SCALE CHECKS        {session.scaleChecks:00}";
            }

            var scaleGoods = scale.ReadSettled();
            bool revealed = sort && record?.firstSortOrder != null;
            display.scale.text = sort || intro ? "— UNIT" : Order.rule == WeightRule.Target && Order.maximumItems > 1 ?
                $"{ScaleController.Sum(scaleGoods):00} / {Order.targetUnits:00} UNIT" : $"{ScaleController.Sum(scaleGoods):00} UNIT";
            display.scaleStatus.text = phase == Phase.Verified ? "VERIFIED" : sort ? "SORT MODE" : scaleGoods.Length > 0 ? "검수 대기" : "저울 대기";
            var sorted = Sorted;
            for (int i = 0; i < sorting.Length; i++)
                display.trayNumbers[i].text = revealed && sorted[i] ? $"{sorted[i].Units:00} UNIT" : "";
            display.packing.text = phase == Phase.Packed ? "포장 완료" : phase == Phase.Verified ?
                (TicketMatchesPack ? "포장 가능" : $"검수 상품을 배치  {AtPack.Length}/{verified.Count}") : "검수 후 포장";
            display.delivery.text = phase is Phase.Shipped or Phase.Complete ? "COMPLETED" :
                CanShip() ? "배송 가능" : "포장 상자 대기";

            WeightDisplay.Button(display.start, intro, intro);
            WeightDisplay.Button(display.verifyScale, !sort && !intro && !complete, Active && NoHolds && scaleGoods.Length > 0);
            WeightDisplay.Button(display.verifySort, sort && !complete, Active && NoHolds && sorted.All(x => x));
            WeightDisplay.Button(display.pack, !intro && !complete, phase == Phase.Verified && NoHolds && TicketMatchesPack);
            WeightDisplay.Button(display.ship, !intro && !complete, CanShip());
            WeightDisplay.Button(display.exit, phase != Phase.Exited, SceneTransition.CanLoad("CentralHall"));
        }

        void ClearStock()
        {
            Cleaning = true;
            foreach (var cube in products) Remove(cube);
            products.Clear();
            Remove(parcel);
            parcel = null;
            verified.Clear();
            leftAligned = rightAligned = false;
            if (leftVisual) leftVisual.localPosition = leftAtRest;
            if (rightVisual) rightVisual.localPosition = rightAtRest;
            Cleaning = false;
        }

        static void Remove(WeightCube cube)
        {
            if (!cube) return;
            cube.Cancel();
            cube.ClearSlot();
            cube.gameObject.SetActive(false);
            Destroy(cube.gameObject);
        }

        void SaveInterruption()
        {
            if (session == null || session.completed || record == null || record.interrupted ||
                phase is Phase.Intro or Phase.Complete or Phase.Exited) return;
            if (!record.orderCompleted)
            {
                record.interrupted = true;
                record.orderSeconds = Time.unscaledTime - orderStarted;
                record.products = Snapshot();
                session.orders.Add(record);
            }
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            Write("shift_interrupted", JsonUtility.ToJson(session));
        }

        WeightProductResult[] Snapshot() => products.Select(x => new WeightProductResult
        {
            objectId = x.ObjectId,
            objectCondition = x.productType,
            assignedWeightUnit = x.Units,
            movementRatio = x.movementRatio,
            spawnPosition = x.SpawnPosition,
            grabCount = x.GrabCount,
            liftCount = x.LiftCount,
            rawHandDisplacement = x.PeakHandLift,
            objectDisplacement = x.PeakObjectLift,
            maxHandGap = x.PeakGap,
            heldSeconds = x.HeldSeconds,
            trackingValid = x.TrackingValid
        }).ToArray();

        static string[] Ids(WeightCube[] goods) => goods.Select(x => x.ObjectId).ToArray();

        void Log(string evt)
        {
            record.products = Snapshot();
            Write(evt, JsonUtility.ToJson(record));
        }

        void Write(string evt, string data)
        {
            try { logger?.Log(orderIndex + 1, Time.unscaledTime - orderStarted, evt, data); }
            catch (IOException e) { Debug.LogWarning($"Weight CSV write failed: {e.Message}", this); }
        }

        void Play(AudioClip clip)
        {
            if (audioSource && clip) audioSource.PlayOneShot(clip);
        }

        void OnDestroy()
        {
            SaveInterruption();
            try { logger?.Close(); }
            catch (IOException e) { Debug.LogWarning($"Weight CSV close failed: {e.Message}", this); }
        }
    }
}
